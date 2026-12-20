using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Monster spawner of the current map (web monster-spawner.js; MapSpawnTable picks the zones by map id), owned by the Zone: fills every spawn zone on
    /// load, schedules a replacement per death (zone.respawnMs) at a random walkable tile at least 60 units from every hero, and places the map's boss
    /// (MapSpawnTable.BossFor) once. Offline a boss never returns in a session (the save decides); online the zone's BossRespawnTimer calls SpawnBoss
    /// 30 minutes after the kill.
    /// </summary>
    public class MonsterSpawner : MonoBehaviour
    {
        const float MinSpawnDistanceFromHero = 60f, RetryMs = 500f;
        string mapId;
        /// <summary>Map this spawner fills (the zone asks it how long the boss stays away).</summary>
        public string MapId { get { return mapId; } }
        Zone homeZone;
        FrostHollowMap.Zone[] zones;
        List<float>[] pending;
        float bossTimer = -1f; // ms until the boss returns (BossAlwaysRespawns maps only), < 0 = none pending

        public static void SpawnAll(Transform parent)
        {
            var go = new GameObject("MonsterSpawner");
            go.transform.SetParent(parent, false);
            MonsterSpawner spawner = go.AddComponent<MonsterSpawner>();
            spawner.mapId = MapRegistry.Current.Id;
            spawner.homeZone = Zone.Main;
            spawner.zones = MapSpawnTable.ZonesFor(spawner.mapId);
            if (SunshoreBeachMap.Is(spawner.mapId))
                spawner.zones = MixBeachCamps(spawner.zones);
            spawner.pending = new List<float>[spawner.zones.Length];
            if (Zone.Main != null) Zone.Main.Spawner = spawner;
            for (int z = 0; z < spawner.zones.Length; z++)
            {
                spawner.pending[z] = new List<float>();
                FrostHollowMap.Zone zone = spawner.zones[z];
                for (int i = 0; i < zone.Count; i++)
                    if (!spawner.SpawnInZone(z, 0f)) Debug.LogWarning("[ZenoniaProto] no free spot for a " + zone.Type + " in " + spawner.mapId + " zone " + z + " (the rect may not fit the map's tiles)");
            }
            spawner.SpawnBoss();
            WantedBossSpawner.Attach(go, Zone.Main, spawner.mapId); // online event boss of the day, if it stands on this map
        }

        // Deal each species across the whole beach, one slot per camp per round.
        // A private slot per monster keeps the same mix on respawn without changing
        // the shared camp definitions used by the world map and ambience.
        static FrostHollowMap.Zone[] MixBeachCamps(FrostHollowMap.Zone[] camps)
        {
            var deck = new List<string>();
            var order = new int[camps.Length];
            int rounds = 0;
            for (int i = 0; i < camps.Length; i++)
            {
                // Insert into a random position in the camp order.
                int j = Random.Range(0, i + 1);
                if (i != j) order[i] = order[j];
                order[j] = i;
                rounds = Mathf.Max(rounds, camps[i].Count);
                for (int n = 0; n < camps[i].Count; n++) deck.Add(camps[i].Type);
            }
            deck.Sort(System.StringComparer.Ordinal);
            var result = new FrostHollowMap.Zone[deck.Count];
            int slot = 0;
            for (int round = 0; round < rounds; round++)
            foreach (int i in order)
            {
                var camp = camps[i];
                if (round >= camp.Count) continue;
                camp.Type = deck[slot];
                camp.Count = 1;
                result[slot++] = camp;
            }
            return result;
        }

        /// <summary>Places the map's boss at its home tile (no-op while a living boss exists or on a map without a boss).</summary>
        public void SpawnBoss()
        {
            MonsterDef def = MapSpawnTable.BossFor(mapId);
            if (def == null) return;
            if (Monster.Boss != null && !Monster.Boss.IsDying) return;
            Vector2Int tile = MapSpawnTable.BossTileFor(mapId);
            Vector2 boss = FrostHollowMap.TileFeet(tile.x, tile.y, 0f);
            Monster.Create(transform.parent, def, boss, -1);
        }

        /// <summary>Compat for the old static call: schedules the replacement of a zone monster that just died.</summary>
        public static void NotifyDeath(int zone)
        {
            if (Zone.Main != null && Zone.Main.Spawner != null) Zone.Main.Spawner.OnDeath(zone);
        }

        /// <summary>Schedules the replacement of a zone monster that just died (boss = zone -1 is ignored).</summary>
        public void OnDeath(int zone)
        {
            if (zone < 0 && MapSpawnTable.BossAlwaysRespawns(mapId)) { bossTimer = MapSpawnTable.BossRespawnMs(mapId); return; } // temporary: boss back like a normal monster
            if (zone < 0 || zone >= pending.Length) return;
            pending[zone].Add(zones[zone].RespawnMs);
        }

        /// <summary>The zone slept for `ms`: every scheduled respawn comes that much closer, the ones already due are placed on the next tick.</summary>
        public void FastForward(float ms)
        {
            for (int z = 0; z < pending.Length; z++) ZenoniaProto.Net.RespawnClock.FastForward(pending[z], ms);
        }

        bool SpawnInZone(int z, float minDist)
        {
            FrostHollowMap.Zone zone = zones[z];
            Vector2 feet = Vector2.zero;
            bool beach = SunshoreBeachMap.Is(mapId);
            float best = -1f;
            for (int attempt = 0; attempt < 30; attempt++)
            {
                Vector2 candidate;
                if (!FrostHollowMap.TryZoneSpot(zone, Vector2.zero, 0f, out candidate)) continue;
                if (MapSpawnTable.NearEntrance(MapRegistry.Current, candidate) ||
                    (minDist > 0f && Zone.Main != null && Zone.Main.Heroes.AnyWithin(candidate, minDist))) continue;
                if (!beach || homeZone == null) { feet = candidate; best = 0f; break; }

                // Prefer a gap of three tiles. Keep the best available spot in narrow camps.
                float gap = float.MaxValue;
                foreach (var other in homeZone.Monsters)
                    if (other != null && !other.IsDying)
                        gap = Mathf.Min(gap, (candidate - other.Feet).sqrMagnitude);
                if (gap > best) { best = gap; feet = candidate; }
                if (best >= 9f * GameConfig.TileUnits * GameConfig.TileUnits) break;
            }
            if (best < 0f) return false;
            Monster m = Monster.Create(transform.parent, MonsterDef.ByType(zone.Type), feet, z);
            if (m != null) m.Passive = zone.Passive;
            return true;
        }

        void Update()
        {
            Zone.Enter(homeZone);
            float dtMs = GameClock.Dt * 1000f;
            if (bossTimer >= 0f && (bossTimer -= dtMs) < 0f) SpawnBoss();
            for (int z = 0; z < pending.Length; z++)
            {
                List<float> timers = pending[z];
                for (int i = timers.Count - 1; i >= 0; i--)
                {
                    timers[i] -= dtMs;
                    if (timers[i] > 0f) continue;
                    if (SpawnInZone(z, MinSpawnDistanceFromHero)) timers.RemoveAt(i);
                    else timers[i] = RetryMs; // no free spot right now: retry shortly
                }
            }
        }

        void OnDestroy() { if (homeZone != null && homeZone.Spawner == this) homeZone.Spawner = null; }
    }
}
