$ErrorActionPreference = "Stop"

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Definition
$modRoot = Split-Path -Parent $scriptDir
$buildScript = Join-Path $scriptDir "build.ps1"
$testProj = Join-Path $modRoot "Tests\CWTR.Tests\CWTR.Tests.csproj"
$assembliesDir = Join-Path $modRoot "1.7\Assemblies"
$dotnetExe = "C:\Program Files\dotnet\dotnet.exe"

$failures = 0

function Step-Pass([string]$msg) {
    Write-Host "[PASS] $msg" -ForegroundColor Green
}

function Step-Fail([string]$msg) {
    Write-Host "[FAIL] $msg" -ForegroundColor Red
    $script:failures++
}

Write-Host "=== Careful With That Rock — Package Verification ===" -ForegroundColor Cyan

# (a) Build via Source\build.ps1 (both dotnet and csc.exe)
Write-Host "`n[1/4] Running Source\build.ps1 (dotnet + csc.exe)..." -ForegroundColor Cyan
try {
    & $buildScript
    if ($LASTEXITCODE -ne 0) {
        Step-Fail "Source\build.ps1 failed with exit code $LASTEXITCODE"
    } else {
        Step-Pass "Source\build.ps1 succeeded (dotnet + csc.exe)"
    }
} catch {
    Step-Fail "Source\build.ps1 threw an error: $($_.Exception.Message)"
}

# (b) Run offline .NET 10 test suite
Write-Host "`n[2/4] Running CWTR.Tests offline suite..." -ForegroundColor Cyan
try {
    & $dotnetExe run --project $testProj -c Release
    if ($LASTEXITCODE -ne 0) {
        Step-Fail "CWTR.Tests failed with exit code $LASTEXITCODE"
    } else {
        Step-Pass "CWTR.Tests passed"
    }
} catch {
    Step-Fail "CWTR.Tests threw an error: $($_.Exception.Message)"
}

# (c) Assert 1.7\Assemblies\ hygiene (ONLY CarefulWithThatRock.dll)
Write-Host "`n[3/4] Checking 1.7\Assemblies\ DLL hygiene..." -ForegroundColor Cyan
if (!(Test-Path $assembliesDir)) {
    Step-Fail "Missing assemblies directory: $assembliesDir"
} else {
    $allEntries = Get-ChildItem -Path $assembliesDir -Force
    $names = @($allEntries | ForEach-Object { $_.Name })
    $forbidden = @("Assembly-CSharp.dll", "UnityStubs.dll", "0Harmony.dll")
    foreach ($f in $forbidden) {
        if ($names -contains $f) {
            Step-Fail "Forbidden dependency leaked into 1.7\Assemblies\: $f"
        }
    }
    if ($allEntries.Count -ne 1 -or $allEntries[0].PSIsContainer -or $allEntries[0].Name -ne "CarefulWithThatRock.dll") {
        Step-Fail "1.7\Assemblies\ must contain ONLY CarefulWithThatRock.dll; found: $($names -join ', ')"
    } else {
        Step-Pass "1.7\Assemblies\ contains ONLY CarefulWithThatRock.dll ($($allEntries[0].Length) bytes)"
    }
}

# (d) Validate XML well-formedness, CWTR_ prefix discipline, and zero extractor artifact leakage
Write-Host "`n[4/4] Validating XML well-formedness, CWTR_ prefixes, and clean-room hygiene..." -ForegroundColor Cyan

# About\About.xml
$aboutPath = Join-Path $modRoot "About\About.xml"
if (!(Test-Path $aboutPath)) {
    Step-Fail "Missing About\About.xml"
} else {
    try {
        [xml]$aboutXml = Get-Content -Path $aboutPath -Raw -Encoding UTF8
        if ($aboutXml.ModMetaData -eq $null) {
            Step-Fail "About\About.xml missing <ModMetaData> root"
        } elseif ($aboutXml.ModMetaData.packageId -ne "null.carefulwiththatrock") {
            Step-Fail "About\About.xml packageId expected 'null.carefulwiththatrock', got '$($aboutXml.ModMetaData.packageId)'"
        } elseif (-not (@($aboutXml.ModMetaData.supportedVersions.li) -contains "1.7")) {
            Step-Fail "About\About.xml supportedVersions missing '1.7'"
        } else {
            Step-Pass "About\About.xml well-formed and valid"
        }
    } catch {
        Step-Fail "About\About.xml XML parse error: $($_.Exception.Message)"
    }
}

# Defs\*.xml
$defsDir = Join-Path $modRoot "Defs"
if (!(Test-Path $defsDir)) {
    Step-Fail "Missing Defs directory"
} else {
    $defFiles = Get-ChildItem -Path $defsDir -Filter "*.xml" -Recurse
    if ($defFiles.Count -eq 0) {
        Step-Fail "No XML files found in Defs\"
    }
    foreach ($file in $defFiles) {
        if (-not $file.Name.StartsWith("CWTR_")) {
            Step-Fail "Defs XML filename must start with CWTR_: $($file.FullName)"
        }
        try {
            [xml]$xml = Get-Content -Path $file.FullName -Raw -Encoding UTF8
            if ($xml.Defs -eq $null) {
                Step-Fail "$($file.Name) missing <Defs> root"
            }
            $defNames = $xml.SelectNodes("//defName")
            foreach ($dn in $defNames) {
                $val = $dn.InnerText.Trim()
                if (-not $val.StartsWith("CWTR_")) {
                    Step-Fail "$($file.Name) contains <defName> without CWTR_ prefix: '$val'"
                }
            }
            Step-Pass "Defs\$($file.Name) well-formed ($($defNames.Count) CWTR_ defNames)"
        } catch {
            Step-Fail "Defs\$($file.Name) XML parse error: $($_.Exception.Message)"
        }
    }
}

# Patches\*.xml
$patchesDir = Join-Path $modRoot "Patches"
if (!(Test-Path $patchesDir)) {
    Step-Fail "Missing Patches directory"
} else {
    $patchFiles = Get-ChildItem -Path $patchesDir -Filter "*.xml" -Recurse
    if ($patchFiles.Count -eq 0) {
        Step-Fail "No XML files found in Patches\"
    }
    foreach ($file in $patchFiles) {
        if (-not $file.Name.StartsWith("CWTR_")) {
            Step-Fail "Patches XML filename must start with CWTR_: $($file.FullName)"
        }
        try {
            [xml]$xml = Get-Content -Path $file.FullName -Raw -Encoding UTF8
            if ($xml.Patch -eq $null) {
                Step-Fail "$($file.Name) missing <Patch> root"
            }
            $addedDefs = $xml.SelectNodes("//value//defName")
            foreach ($dn in $addedDefs) {
                $val = $dn.InnerText.Trim()
                if (-not $val.StartsWith("CWTR_")) {
                    Step-Fail "$($file.Name) adds <defName> without CWTR_ prefix: '$val'"
                }
            }
            $classAttrs = $xml.SelectNodes("//li[@Class]")
            foreach ($node in $classAttrs) {
                $cls = $node.GetAttribute("Class")
                if ($cls.StartsWith("CarefulWithThatRock.") -and ($cls.IndexOf("CWTR_") -lt 0) -and ($cls.IndexOf("MuscleRanged") -lt 0)) {
                    Step-Fail "$($file.Name) references CWTR class without CWTR_ prefix: '$cls'"
                }
            }
            Step-Pass "Patches\$($file.Name) well-formed and CWTR_ compliant"
        } catch {
            Step-Fail "Patches\$($file.Name) XML parse error: $($_.Exception.Message)"
        }
    }
}

# Languages\English\Keyed\*.xml
$keyedDir = Join-Path $modRoot "Languages\English\Keyed"
if (!(Test-Path $keyedDir)) {
    Step-Fail "Missing Languages\English\Keyed directory"
} else {
    $keyFiles = Get-ChildItem -Path $keyedDir -Filter "*.xml" -Recurse
    if ($keyFiles.Count -eq 0) {
        Step-Fail "No XML files found in Languages\English\Keyed\"
    }
    foreach ($file in $keyFiles) {
        if (-not $file.Name.StartsWith("CWTR_")) {
            Step-Fail "Keyed XML filename must start with CWTR_: $($file.FullName)"
        }
        try {
            [xml]$xml = Get-Content -Path $file.FullName -Raw -Encoding UTF8
            if ($xml.LanguageData -eq $null) {
                Step-Fail "$($file.Name) missing <LanguageData> root"
            }
            $keyCount = 0
            foreach ($child in $xml.LanguageData.ChildNodes) {
                if ($child.NodeType -eq [System.Xml.XmlNodeType]::Element) {
                    $keyCount++
                    if (-not $child.Name.StartsWith("CWTR_")) {
                        Step-Fail "$($file.Name) contains key without CWTR_ prefix: <$($child.Name)>"
                    }
                }
            }
            Step-Pass "Keyed\$($file.Name) well-formed ($keyCount CWTR_ keys)"
        } catch {
            Step-Fail "Keyed\$($file.Name) XML parse error: $($_.Exception.Message)"
        }
    }
}

# Clean-room artifact check: zero Hediff-Extractor/Exports or Feature-Mappings artifacts inside Careful-With-That-Rock
$forbiddenPathPatterns = @("Hediff-Extractor", "Exports", "Feature-Mappings", "All-Hediffs-Catalog", "Core-and-DLCs-Hediffs")
$repoEntries = Get-ChildItem -Path $modRoot -Recurse -Force | Where-Object {
    $_.FullName -notmatch '\\(bin|obj)\\'
}
$artifactHits = @()
foreach ($entry in $repoEntries) {
    $rel = $entry.FullName.Substring($modRoot.Length).TrimStart('\', '/')
    foreach ($pat in $forbiddenPathPatterns) {
        if ($entry.Name -like "*$pat*" -or $rel -like "*$pat*") {
            $artifactHits += $rel
        }
    }
}
if ($artifactHits.Count -gt 0) {
    Step-Fail "Detected Hediff-Extractor / Feature-Mappings artifacts in mod folder: $($artifactHits -join ', ')"
} else {
    Step-Pass "Zero Hediff-Extractor/Exports or Feature-Mappings artifacts inside Careful-With-That-Rock"
}

Write-Host ""
if ($failures -gt 0) {
    Write-Host "PACKAGE VERIFICATION FAILED ($failures issue(s))." -ForegroundColor Red
    exit 1
}

Write-Host "PACKAGE VERIFICATION SUCCEEDED (0 failures)." -ForegroundColor Green
exit 0
