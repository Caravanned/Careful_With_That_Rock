using System;
using System.Collections.Generic;

namespace CarefulWithThatRock.Tests
{
    internal sealed class TestAssertionException : Exception
    {
        public TestAssertionException(string message) : base(message) { }
    }

    internal static class TestHarness
    {
        private static int _totalPassed;
        private static int _totalFailed;
        private static int _suitePassed;
        private static int _suiteFailed;
        private static string _currentSuite = string.Empty;

        public static void BeginSuite(string suiteName)
        {
            _currentSuite = suiteName;
            _suitePassed = 0;
            _suiteFailed = 0;
            Console.WriteLine();
            Console.WriteLine("=== " + suiteName + " ===");
        }

        public static void EndSuite()
        {
            Console.WriteLine($"--- {_currentSuite}: {_suitePassed}/{_suitePassed + _suiteFailed} passed ---");
        }

        public static void Run(string testId, string description, Action testBody)
        {
            try
            {
                testBody();
                _suitePassed++;
                _totalPassed++;
                Console.WriteLine($"  [PASS] {testId}: {description}");
            }
            catch (Exception ex)
            {
                _suiteFailed++;
                _totalFailed++;
                Console.WriteLine($"  [FAIL] {testId}: {description}");
                Console.WriteLine($"         {ex.Message}");
            }
        }

        public static void AssertTrue(bool condition, string message = null)
        {
            if (!condition)
            {
                throw new TestAssertionException(message ?? "Expected condition to be true, but was false.");
            }
        }

        public static void AssertFalse(bool condition, string message = null)
        {
            if (condition)
            {
                throw new TestAssertionException(message ?? "Expected condition to be false, but was true.");
            }
        }

        public static void AssertEqual<T>(T actual, T expected, string message = null)
        {
            if (!EqualityComparer<T>.Default.Equals(actual, expected))
            {
                string prefix = string.IsNullOrEmpty(message) ? string.Empty : message + " — ";
                throw new TestAssertionException($"{prefix}Expected <{expected}>, got <{actual}>.");
            }
        }

        public static void AssertNear(float actual, float expected, float tol, string message = null)
        {
            if (float.IsNaN(actual) || float.IsInfinity(actual) || Math.Abs(actual - expected) > tol)
            {
                string prefix = string.IsNullOrEmpty(message) ? string.Empty : message + " — ";
                throw new TestAssertionException($"{prefix}Expected {expected:G6} ± {tol:G4}, got {actual:G6}.");
            }
        }

        public static int TotalPassed => _totalPassed;
        public static int TotalFailed => _totalFailed;
    }

    internal static class Program
    {
        private static int Main(string[] args)
        {
            Console.WriteLine("Careful With That Rock — Offline Core Test Suite");

            MathTests.RunAll();
            ClassifierTests.RunAll();
            StateMachineTests.RunAll();
            Spec07And08Tests.RunAll();

            int total = TestHarness.TotalPassed + TestHarness.TotalFailed;
            Console.WriteLine();
            Console.WriteLine($"SUMMARY: {TestHarness.TotalPassed}/{total} tests passed, {TestHarness.TotalFailed} failed.");
            return TestHarness.TotalFailed == 0 && total > 0 ? 0 : 1;
        }
    }
}
