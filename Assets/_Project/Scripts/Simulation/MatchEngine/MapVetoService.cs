using System;
using System.Collections.Generic;
using CSManager.Core.Random;
using CSManager.Domain.MatchEngine;
using CSManager.Domain.Organization;

namespace CSManager.Simulation.MatchEngine
{
    public static class MapVetoService
    {
        public static List<string> SelectMapsForSeries(
            Team teamA,
            Team teamB,
            IReadOnlyList<string> activeMapPool,
            SeriesFormat format,
            IRandom rng)
        {
            var pool = new List<string>(activeMapPool != null && activeMapPool.Count > 0
                ? activeMapPool
                : new[] { "de_mirage", "de_inferno", "de_nuke", "de_dust2", "de_overpass" });

            int needed = (int)format;
            if (pool.Count <= needed)
            {
                return pool;
            }

            var picked = new List<string>();
            bool teamATurn = rng.Chance(0.5);

            // Alternate bans while enough maps remain for picks + decider
            while (pool.Count > needed && (picked.Count == 0 ? pool.Count > needed : true))
            {
                if (format == SeriesFormat.Bo1 && pool.Count > 1)
                {
                    BanWorstMap(teamATurn ? teamA : teamB, pool);
                    teamATurn = !teamATurn;
                    continue;
                }

                if (format == SeriesFormat.Bo3 && pool.Count > 5)
                {
                    BanWorstMap(teamATurn ? teamA : teamB, pool);
                    teamATurn = !teamATurn;
                    continue;
                }

                break;
            }

            if (format == SeriesFormat.Bo1)
            {
                return new List<string> { pool[0] };
            }

            // Pick maps for Bo3 / Bo5
            int picksPerSide = format == SeriesFormat.Bo3 ? 1 : 2;
            for (int i = 0; i < picksPerSide && pool.Count > 1; i++)
            {
                picked.Add(PickBestMap(teamA, pool));
                if (pool.Count > 1)
                {
                    picked.Add(PickBestMap(teamB, pool));
                }
            }

            // Remaining ban(s) down to 1 decider
            while (pool.Count > 1 && picked.Count < needed)
            {
                if (pool.Count > 2)
                {
                    BanWorstMap(teamATurn ? teamA : teamB, pool);
                    teamATurn = !teamATurn;
                }
                else
                {
                    break;
                }
            }

            if (picked.Count < needed && pool.Count > 0)
            {
                picked.Add(pool[rng.NextInt(pool.Count)]);
            }

            return picked;
        }

        public static float GetMapComfort(Team team, string mapId)
        {
            if (team?.MapComforts == null) return 60f;
            for (int i = 0; i < team.MapComforts.Count; i++)
            {
                if (string.Equals(team.MapComforts[i].MapId, mapId, StringComparison.OrdinalIgnoreCase))
                {
                    return team.MapComforts[i].Comfort;
                }
            }
            return 60f;
        }

        private static void BanWorstMap(Team team, List<string> pool)
        {
            int worstIdx = 0;
            float worstComfort = float.MaxValue;
            for (int i = 0; i < pool.Count; i++)
            {
                float c = GetMapComfort(team, pool[i]);
                if (c < worstComfort)
                {
                    worstComfort = c;
                    worstIdx = i;
                }
            }
            pool.RemoveAt(worstIdx);
        }

        private static string PickBestMap(Team team, List<string> pool)
        {
            int bestIdx = 0;
            float bestComfort = float.MinValue;
            for (int i = 0; i < pool.Count; i++)
            {
                float c = GetMapComfort(team, pool[i]);
                if (c > bestComfort)
                {
                    bestComfort = c;
                    bestIdx = i;
                }
            }

            string picked = pool[bestIdx];
            pool.RemoveAt(bestIdx);
            return picked;
        }
    }
}
