using System;
using System.Collections.Generic;
using CSManager.Core.Random;
using CSManager.Core.Time;
using CSManager.Domain.Organization;
using CSManager.Domain.Players;
using CSManager.Domain.World;

namespace CSManager.Simulation.Players
{
    /// <summary>
    /// Simulates daily fatigue/form/morale and weekly attribute growth, individualized aging decline,
    /// retirements, and youth regen spawns across the global player pool.
    /// </summary>
    public static class PlayerProgressionService
    {
        public static void ProcessDay(WorldState state, GameDate currentDate, IRandom rng)
        {
            if (state?.Players == null) return;

            bool isWeeklyProgressionDay = currentDate.DayOfWeek == DayOfWeek.Monday;
            bool isYearRollover = currentDate.Month == 1 && currentDate.Day == 1;

            if (isYearRollover || currentDate.Day == 1)
            {
                PlayerWorldSeeder.SpawnDueHistoricalProspects(state, currentDate, rng);
            }

            int retirements = 0;

            for (int i = 0; i < state.Players.Count; i++)
            {
                Player p = state.Players[i];
                if (p.Status == RosterStatus.Retired) continue;

                // Daily fatigue recovery & mild form mean reversion
                float disciplineBonus = (p.Mental.Discipline / 100f) * 2.5f;
                p.Fatigue = Math.Max(0f, p.Fatigue - (3.0f + disciplineBonus));

                float formTarget = 50f + (p.Morale - 50f) * 0.25f;
                p.CurrentForm = PlayerFactory.ClampStat(
                    p.CurrentForm + (formTarget - p.CurrentForm) * 0.04f + rng.Range(-0.6f, 0.6f),
                    10f,
                    99f);

                if (!isWeeklyProgressionDay) continue;

                GameDate birthDate = GameDate.Parse(p.BirthDateIso);
                int age = Math.Max(15, currentDate.CalculateAge(birthDate));

                ApplyWeeklyAttributeProgression(p, age, rng);
                p.MarketValue = PlayerFactory.CalculateMarketValue(p, currentDate, state.ActiveRuleset);

                if (ShouldRetire(p, age, rng))
                {
                    RetirePlayer(state, p, currentDate);
                    retirements++;
                }
            }

            // Spawn young regens to replace retired veterans
            for (int r = 0; r < retirements; r++)
            {
                SpawnYouthRegen(state, currentDate, rng);
            }

            // On annual rollover, prune non-legend retired players so endless multi-decade saves stay compact
            if (isYearRollover && state.Players.Count > 2200)
            {
                state.Players.RemoveAll(p =>
                    p.Status == RosterStatus.Retired &&
                    p.Popularity < 600 &&
                    string.Equals(p.InspiredBy, "Procedural Talent", StringComparison.Ordinal));
            }
        }

        private static void ApplyWeeklyAttributeProgression(Player p, int age, IRandom rng)
        {
            PlayerGameplayAttributes g = p.Gameplay;
            PlayerMentalAttributes m = p.Mental;

            float fatiguePenalty = p.Fatigue > 65f ? 0.55f : 1.0f;
            float driveFactor = ((m.Motivation + m.Ambition + m.Discipline) / 300f) * fatiguePenalty;
            float activeTeamBonus = (p.Status == RosterStatus.Starter || p.Status == RosterStatus.Academy) ? 1.15f : 0.70f;
            float headroom = Math.Max(0f, p.Potential - p.OverallRating);

            if (age <= 22)
            {
                // Growth phase toward Potential
                float baseGain = (0.06f + headroom * 0.012f) * driveFactor * activeTeamBonus;
                g.Aim = Clamp(g.Aim + baseGain * rng.Range(0.7f, 1.3f));
                g.Reflexes = Clamp(g.Reflexes + baseGain * rng.Range(0.6f, 1.2f));
                g.Movement = Clamp(g.Movement + baseGain * rng.Range(0.6f, 1.2f));
                g.CrosshairPlacement = Clamp(g.CrosshairPlacement + baseGain * rng.Range(0.8f, 1.3f));
                g.GameSense = Clamp(g.GameSense + baseGain * 1.15f);
                g.Positioning = Clamp(g.Positioning + baseGain * 1.10f);
                g.UtilityUsage = Clamp(g.UtilityUsage + baseGain * 1.10f);
                g.Trading = Clamp(g.Trading + baseGain);
                g.EntryFragging = Clamp(g.EntryFragging + baseGain * 0.9f);
                g.Clutch = Clamp(g.Clutch + baseGain * 0.85f);
                g.Communication = Clamp(g.Communication + baseGain * 0.95f);
                g.Consistency = Clamp(g.Consistency + baseGain * 0.85f);
                g.Adaptability = Clamp(g.Adaptability + baseGain * 0.9f);
            }
            else if (age <= 27)
            {
                // Peak plateau + tactical/mental maturity
                float tacticalGain = 0.035f * driveFactor * activeTeamBonus * (headroom > 2f ? 1.3f : 0.6f);
                g.GameSense = Clamp(g.GameSense + tacticalGain);
                g.Positioning = Clamp(g.Positioning + tacticalGain * 0.9f);
                g.UtilityUsage = Clamp(g.UtilityUsage + tacticalGain * 0.9f);
                g.Clutch = Clamp(g.Clutch + tacticalGain * 0.8f);
                m.Leadership = Clamp(m.Leadership + tacticalGain * (p.PrimaryRole == PlayerRole.IGL ? 1.4f : 0.7f));
                m.StressResistance = Clamp(m.StressResistance + tacticalGain * 0.7f);
            }
            else
            {
                // Individualized aging decline: LongevityFactor and Discipline slow decay; IGL/Support retain tactical stats
                float yearsOverPeak = age - 27;
                float resistance = Math.Max(0.45f, p.LongevityFactor * (0.75f + m.Discipline / 400f));
                float mechDecay = (0.025f + yearsOverPeak * 0.012f) / resistance;

                g.Reflexes = Clamp(g.Reflexes - mechDecay * rng.Range(0.8f, 1.4f));
                g.Movement = Clamp(g.Movement - mechDecay * rng.Range(0.7f, 1.3f));
                g.EntryFragging = Clamp(g.EntryFragging - mechDecay * rng.Range(0.6f, 1.2f));
                g.Aim = Clamp(g.Aim - mechDecay * 0.55f);

                // Tactical & leadership wisdom can still slightly rise or stay stable early in 30s
                if (age <= 32 && (p.PrimaryRole == PlayerRole.IGL || p.PrimaryRole == PlayerRole.Support))
                {
                    g.GameSense = Clamp(g.GameSense + 0.015f * resistance);
                    m.Leadership = Clamp(m.Leadership + 0.02f * resistance);
                }
                else if (age >= 33)
                {
                    g.GameSense = Clamp(g.GameSense - mechDecay * 0.30f);
                    g.Consistency = Clamp(g.Consistency - mechDecay * 0.35f);
                }
            }
        }

        private static bool ShouldRetire(Player p, int age, IRandom rng)
        {
            if (age < 32) return false;
            if (age >= 38) return true;

            float roleGrace = p.PrimaryRole == PlayerRole.IGL ? 2.5f : 0f;
            float effectiveAge = age - roleGrace - (p.LongevityFactor - 1.0f) * 3.0f;
            if (effectiveAge < 33f) return false;

            double chance = 0.008 + Math.Max(0.0, effectiveAge - 33.0) * 0.015;
            return rng.Chance(chance);
        }

        private static void RetirePlayer(WorldState state, Player p, GameDate currentDate)
        {
            if (!string.IsNullOrEmpty(p.TeamId))
            {
                Team team = state.Teams.Find(t => string.Equals(t.Id, p.TeamId, StringComparison.Ordinal));
                if (team != null)
                {
                    team.RosterPlayerIds.Remove(p.Id);
                    team.StarterSlots.RemoveAll(s => string.Equals(s.PlayerId, p.Id, StringComparison.Ordinal));
                }
            }

            if (p.CareerHistory != null && p.CareerHistory.Count > 0)
            {
                CareerHistoryEntry last = p.CareerHistory[p.CareerHistory.Count - 1];
                if (last.ToYear == 0)
                {
                    last.ToYear = currentDate.Year;
                }
            }

            p.OrganizationId = string.Empty;
            p.TeamId = string.Empty;
            p.Status = RosterStatus.Retired;
            p.Contract = new PlayerContract();

            state.NewsFeed.Insert(0, new NewsItem
            {
                Id = $"news_ret_{p.Id}_{currentDate.Year}",
                DateIso = currentDate.ToIsoString(),
                Category = NewsCategory.World,
                Headline = $"{p.Nickname} Announces Retirement",
                Body = $"Veteran {p.PrimaryRole} {p.FullName} hangs up the mouse after a storied career.",
                RelatedOrgId = string.Empty
            });
        }

        private static void SpawnYouthRegen(WorldState state, GameDate currentDate, IRandom rng)
        {
            var roles = (PlayerRole[])Enum.GetValues(typeof(PlayerRole));
            var regions = (Domain.Common.EsportsRegion[])Enum.GetValues(typeof(Domain.Common.EsportsRegion));

            PlayerRole role = roles[rng.NextInt(roles.Length)];
            Domain.Common.EsportsRegion region = regions[rng.NextInt(regions.Length)];
            int age = rng.Range(16, 19);
            float skill = rng.Range(46f, 64f);
            float potential = Clamp(skill + rng.Range(16f, 34f));

            string id = $"ply_regen_{currentDate.Year}_{Guid.NewGuid().ToString("N").Substring(0, 8)}";
            Player regen = PlayerFactory.CreateProceduralPlayer(id, region, skill, potential, currentDate, state.ActiveRuleset, rng, role, age);
            state.Players.Add(regen);
        }

        private static float Clamp(float value)
        {
            return Math.Max(20f, Math.Min(99f, value));
        }
    }
}
