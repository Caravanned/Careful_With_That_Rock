using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using RimWorld;
using Verse;
using CarefulWithThatRock.Core;

namespace CarefulWithThatRock.Patches
{
    public sealed class CWTR_FlightRegistry : GameComponent, ICWTR_FlightRegistry
    {
        private sealed class TrackedEntry
        {
            public ProjectileInstanceData Data;
            public bool IsActiveInFlight;
        }

        private readonly object _sync = new object();
        private ConditionalWeakTable<Projectile, TrackedEntry> _table = new ConditionalWeakTable<Projectile, TrackedEntry>();
        private Dictionary<int, ProjectileInstanceData> _savedById = new Dictionary<int, ProjectileInstanceData>();
        private readonly Dictionary<int, WeakReference> _liveRefs = new Dictionary<int, WeakReference>();

        public CWTR_FlightRegistry()
        {
            if (CWTR_ModContext.FlightRegistry == null)
            {
                CWTR_ModContext.FlightRegistry = this;
            }
        }

        public CWTR_FlightRegistry(Game game)
        {
            CWTR_ModContext.FlightRegistry = this;
        }

        public override void StartedNewGame()
        {
            base.StartedNewGame();
            lock (_sync)
            {
                _savedById.Clear();
                _liveRefs.Clear();
                Volatile.Write(ref _table, new ConditionalWeakTable<Projectile, TrackedEntry>());
            }
            CWTR_ModContext.FlightRegistry = this;
            CWTR_Debug.SetTrackedProjectiles(0);
        }

        public override void FinalizeInit()
        {
            base.FinalizeInit();
            CWTR_ModContext.FlightRegistry = this;
        }

        public override void LoadedGame()
        {
            base.LoadedGame();
            CWTR_ModContext.FlightRegistry = this;
            RehydrateFromSavedIds();
        }

        public override void ExposeData()
        {
            base.ExposeData();
            lock (_sync)
            {
                if (Scribe.mode == LoadSaveMode.Saving)
                {
                    PruneDeadEntriesLocked();
                    if (CWTR_Debug.Enabled(CWTR_DebugChannel.SaveLoad))
                    {
                        CWTR_Debug.Log(
                            CWTR_DebugChannel.SaveLoad,
                            string.Format("Saving {0} tracked mid-flight CWTR projectiles.", _savedById.Count));
                    }
                }

                Scribe_Collections.Look(ref _savedById, "trackedProjectiles", LookMode.Value, LookMode.Deep);
                if (_savedById == null)
                {
                    _savedById = new Dictionary<int, ProjectileInstanceData>();
                }
            }
        }

        public void RegisterProjectile(Projectile proj, ProjectileInstanceData data)
        {
            if (proj == null || data == null || proj.Destroyed)
            {
                return;
            }

            lock (_sync)
            {
                ConditionalWeakTable<Projectile, TrackedEntry> table = Volatile.Read(ref _table);
                TrackedEntry entry;
                if (!table.TryGetValue(proj, out entry))
                {
                    entry = new TrackedEntry();
                    table.Add(proj, entry);
                }

                entry.Data = data;
                if (!entry.IsActiveInFlight)
                {
                    entry.IsActiveInFlight = true;
                    CWTR_Debug.IncrementTrackedProjectiles();
                }

                int id = proj.thingIDNumber;
                if (id > 0)
                {
                    _savedById[id] = data;
                    _liveRefs[id] = new WeakReference(proj);
                }
            }
        }

        public bool TryGetProjectileData(Projectile proj, out ProjectileInstanceData data)
        {
            if (proj == null)
            {
                data = null;
                return false;
            }

            ConditionalWeakTable<Projectile, TrackedEntry> table = Volatile.Read(ref _table);
            TrackedEntry entry;
            if (table != null && table.TryGetValue(proj, out entry) && entry != null && entry.Data != null)
            {
                data = entry.Data;
                return true;
            }

            data = null;
            return false;
        }

        public void UnregisterProjectile(Projectile proj)
        {
            if (proj == null)
            {
                return;
            }

            lock (_sync)
            {
                ConditionalWeakTable<Projectile, TrackedEntry> table = Volatile.Read(ref _table);
                TrackedEntry entry;
                if (table != null && table.TryGetValue(proj, out entry))
                {
                    if (entry != null && entry.IsActiveInFlight)
                    {
                        entry.IsActiveInFlight = false;
                        CWTR_Debug.DecrementTrackedProjectiles();
                    }
                }

                int id = proj.thingIDNumber;
                if (id > 0)
                {
                    _savedById.Remove(id);
                    _liveRefs.Remove(id);
                }
            }
        }

        public void ReconcileActiveCount()
        {
            lock (_sync)
            {
                PruneDeadEntriesLocked();
                CWTR_Debug.SetTrackedProjectiles(_savedById.Count);
            }
        }

        private void PruneDeadEntriesLocked()
        {
            if (_liveRefs.Count == 0 && _savedById.Count == 0)
            {
                return;
            }

            List<int> toRemove = new List<int>();
            foreach (KeyValuePair<int, WeakReference> kvp in _liveRefs)
            {
                WeakReference wr = kvp.Value;
                Projectile p = wr != null ? (wr.Target as Projectile) : null;
                if (p == null || p.Destroyed || !p.Spawned)
                {
                    toRemove.Add(kvp.Key);
                    if (p != null)
                    {
                        ConditionalWeakTable<Projectile, TrackedEntry> table = Volatile.Read(ref _table);
                        TrackedEntry entry;
                        if (table != null && table.TryGetValue(p, out entry) && entry != null)
                        {
                            entry.IsActiveInFlight = false;
                        }
                    }
                }
            }

            for (int i = 0; i < toRemove.Count; i++)
            {
                int id = toRemove[i];
                _liveRefs.Remove(id);
                _savedById.Remove(id);
            }

            List<int> orphanedIds = null;
            foreach (KeyValuePair<int, ProjectileInstanceData> kvp in _savedById)
            {
                if (kvp.Value == null || !_liveRefs.ContainsKey(kvp.Key))
                {
                    if (orphanedIds == null)
                    {
                        orphanedIds = new List<int>();
                    }
                    orphanedIds.Add(kvp.Key);
                }
            }

            if (orphanedIds != null)
            {
                for (int i = 0; i < orphanedIds.Count; i++)
                {
                    _savedById.Remove(orphanedIds[i]);
                }
            }

            if (toRemove.Count > 0 || (orphanedIds != null && orphanedIds.Count > 0))
            {
                CWTR_Debug.SetTrackedProjectiles(_savedById.Count);
            }
        }

        private void RehydrateFromSavedIds()
        {
            lock (_sync)
            {
                ConditionalWeakTable<Projectile, TrackedEntry> newTable = new ConditionalWeakTable<Projectile, TrackedEntry>();
                Dictionary<int, ProjectileInstanceData> surviving = new Dictionary<int, ProjectileInstanceData>();
                _liveRefs.Clear();

                if (_savedById != null && _savedById.Count > 0 && Find.Maps != null)
                {
                    List<Map> maps = Find.Maps;
                    for (int m = 0; m < maps.Count; m++)
                    {
                        Map map = maps[m];
                        if (map == null || map.listerThings == null)
                        {
                            continue;
                        }

                        List<Thing> projs = map.listerThings.ThingsInGroup(ThingRequestGroup.Projectile);
                        if (projs == null)
                        {
                            continue;
                        }

                        for (int i = 0; i < projs.Count; i++)
                        {
                            Projectile p = projs[i] as Projectile;
                            if (p == null || p.Destroyed || p.thingIDNumber <= 0)
                            {
                                continue;
                            }

                            ProjectileInstanceData data;
                            if (_savedById.TryGetValue(p.thingIDNumber, out data) && data != null)
                            {
                                TrackedEntry entry = new TrackedEntry();
                                entry.Data = data;
                                entry.IsActiveInFlight = true;
                                newTable.Add(p, entry);

                                surviving[p.thingIDNumber] = data;
                                _liveRefs[p.thingIDNumber] = new WeakReference(p);

                                if (data.IsNonLethal && p.damageDefOverride == null)
                                {
                                    p.damageDefOverride = DamageDefOf.Blunt;
                                }
                            }
                        }
                    }
                }

                _savedById = surviving;
                Volatile.Write(ref _table, newTable);
                CWTR_Debug.SetTrackedProjectiles(surviving.Count);

                if (CWTR_Debug.Enabled(CWTR_DebugChannel.SaveLoad))
                {
                    CWTR_Debug.Log(
                        CWTR_DebugChannel.SaveLoad,
                        string.Format("Rehydrated {0} mid-flight CWTR projectiles after load.", surviving.Count));
                }
            }
        }
    }
}
