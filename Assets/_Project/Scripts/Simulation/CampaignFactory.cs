using System;
using System.Collections.Generic;
using CSManager.Core.Random;
using CSManager.Core.Time;
using CSManager.Domain.Common;
using CSManager.Domain.Organization;
using CSManager.Domain.Timeline;
using CSManager.Domain.Media;
using CSManager.Domain.World;
using CSManager.Simulation.AI;
using CSManager.Simulation.Competitions;
using CSManager.Simulation.Finance;
using CSManager.Simulation.Media;
using CSManager.Simulation.Players;
using CSManager.Simulation.Staff;

namespace CSManager.Simulation
{
    /// <summary>
    /// Creates a new WorldState snapshot tailored to the chosen historical start date and mode (A or B).
    /// </summary>
    public static class CampaignFactory
    {
        private static readonly string[] ProceduralPrefixes =
        {
            "Nova", "Iron", "Apex", "Zero", "Pulse", "Vortex", "Shadow", "Cobalt",
            "Arctic", "Crimson", "Delta", "Vertex", "Horizon", "Titan", "Valiant", "Kinetic",
            "Nord", "Boreal", "Phantom", "Ember", "Storm", "Vanguard", "Solar", "Obsidian",
            "Hyper", "Nexus", "Vector", "Aegis", "Spectra", "Onyx", "Rift", "Strife"
        };

        private static readonly string[] ProceduralSuffixes =
        {
            "Esports", "Gaming", "United", "Five", "Syndicate", "Collective", "Legion", "Club",
            "Force", "Unit", "Crew", "Division", "Core", "Works", "Squad", "Pro",
            "Clan", "Academy", "Rising", "Network", "House", "Stars", "Dynamic", "Project"
        };

        private static readonly string[] ProceduralColors =
        {
            "#38BDF8", "#F59E0B", "#EF4444", "#22C55E", "#8B5CF6", "#EC4899",
            "#14B8A6", "#F97316", "#6366F1", "#EAB308", "#06B6D4", "#84CC16"
        };

        public static WorldState CreateNewCampaign(CampaignCreateConfig config)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            GameDate startDate = GameDate.Parse(config.StartDateIso);
            var rng = new SeededRandom(config.Seed == 0 ? 1UL : config.Seed);

            var timeline = new TimelineService(
                HistoricalTimelineCatalog.CreateBase2012Ruleset(),
                HistoricalTimelineCatalog.GetGlobalMilestones(),
                startDate);

            EraRuleset ruleset = timeline.CurrentRuleset;

            var state = new WorldState
            {
                SchemaVersion = WorldState.CurrentSchemaVersion,
                CampaignId = "cmp_" + Guid.NewGuid().ToString("N"),
                CampaignName = string.IsNullOrWhiteSpace(config.CampaignName) ? "New Career" : config.CampaignName.Trim(),
                Seed = config.Seed,
                StartDateIso = startDate.ToIsoString(),
                CurrentDateIso = startDate.ToIsoString(),
                ActiveRuleset = ruleset.Clone(),
                TriggeredMilestoneIds = new List<string>(timeline.TriggeredMilestoneIds)
            };

            // 1. Add historical organizations active in or before the chosen start year
            IReadOnlyList<HistoricalOrgTemplate> templates = HistoricalOrgCatalog.GetAllTemplates();
            for (int i = 0; i < templates.Count; i++)
            {
                HistoricalOrgTemplate t = templates[i];
                if (t.ActiveFromYear > startDate.Year)
                {
                    continue;
                }

                bool isPlayer = config.StartMode == CareerStartMode.ExistingOrganization &&
                                string.Equals(config.SelectedExistingOrgTemplateId, t.TemplateId, StringComparison.Ordinal);

                var org = new Organization
                {
                    Id = t.TemplateId,
                    Name = t.Name,
                    Tag = t.Tag,
                    InspiredBy = t.InspiredBy,
                    Region = t.Region,
                    CountryCode = t.CountryCode,
                    FoundedDateIso = new GameDate(t.ActiveFromYear, 1, 1).ToIsoString(),
                    LogoPresetId = "logo_" + t.TemplateId,
                    Colors = t.Colors.Clone(),
                    Balance = Math.Round(t.BaseBalance2025 * ruleset.EconomyScaleMultiplier, 0),
                    Reputation = t.BaseReputation,
                    FanBase = t.BaseReputation * 120,
                    IsPlayerControlled = isPlayer
                };

                var team = new Team
                {
                    Id = "team_" + t.TemplateId,
                    OrganizationId = org.Id,
                    Name = org.Name,
                    Tag = org.Tag,
                    InspiredBy = t.InspiredBy,
                    Region = org.Region,
                    Tier = t.Tier,
                    HltvPoints = CalculateInitialPoints(t.BaseReputation, t.Tier),
                    VrsPoints = ruleset.HasVrsRanking ? CalculateInitialPoints(t.BaseReputation, t.Tier) * 1.5 : 0.0
                };

                org.TeamIds.Add(team.Id);
                state.Organizations.Add(org);
                state.Teams.Add(team);

                if (isPlayer)
                {
                    state.PlayerOrgId = org.Id;
                }
            }

            // 2. Handle Mode B (Create Your Organization) or fallback if Mode A template wasn't active in chosen year
            if (config.StartMode == CareerStartMode.CreateYourOrganization || string.IsNullOrEmpty(state.PlayerOrgId))
            {
                Organization customOrg = CreateCustomPlayerOrg(config, startDate, ruleset);
                Team customTeam = new Team
                {
                    Id = "team_player_main",
                    OrganizationId = customOrg.Id,
                    Name = customOrg.Name,
                    Tag = customOrg.Tag,
                    InspiredBy = "Player Custom Organization",
                    Region = customOrg.Region,
                    Tier = DifficultyToTier(config.Difficulty),
                    HltvPoints = Math.Max(5.0, customOrg.Reputation * 0.2),
                    VrsPoints = ruleset.HasVrsRanking ? Math.Max(100.0, customOrg.Reputation * 0.8) : 0.0
                };

                customOrg.TeamIds.Add(customTeam.Id);
                state.Organizations.Insert(0, customOrg);
                state.Teams.Insert(0, customTeam);
                state.PlayerOrgId = customOrg.Id;
            }

            // 3. Populate procedural regional clubs up to era-appropriate TargetWorldTeamCount
            int targetCount = Math.Max(state.Teams.Count, ruleset.TargetWorldTeamCount);
            int seq = 1;
            while (state.Teams.Count < targetCount)
            {
                EsportsRegion region = PickRegionForEra(rng, startDate.Year);
                TeamTier tier = rng.Chance(0.25) ? TeamTier.Tier2 : (rng.Chance(0.65) ? TeamTier.Tier3 : TeamTier.Amateur);
                int rep = tier == TeamTier.Tier2 ? rng.Range(420, 650) : (tier == TeamTier.Tier3 ? rng.Range(220, 420) : rng.Range(80, 220));

                string prefix = ProceduralPrefixes[rng.NextInt(ProceduralPrefixes.Length)];
                string suffix = ProceduralSuffixes[rng.NextInt(ProceduralSuffixes.Length)];
                string name = $"{prefix} {suffix} #{seq}";
                string tag = MakeTag(prefix, seq);
                string orgId = $"org_proc_{seq:D4}";
                string teamId = $"team_proc_{seq:D4}";

                var procOrg = new Organization
                {
                    Id = orgId,
                    Name = name,
                    Tag = tag,
                    InspiredBy = "Procedural Regional Club",
                    Region = region,
                    CountryCode = RegionToDefaultCountry(region),
                    FoundedDateIso = startDate.AddDays(-rng.Range(30, 720)).ToIsoString(),
                    LogoPresetId = "logo_shield_01",
                    Colors = new BrandColors(ProceduralColors[rng.NextInt(ProceduralColors.Length)], "#0F172A", "#F8FAFC"),
                    Balance = Math.Round(rng.Range(25_000, 450_000) * ruleset.EconomyScaleMultiplier, 0),
                    Reputation = rep,
                    FanBase = rep * rng.Range(15, 50),
                    IsPlayerControlled = false
                };

                var procTeam = new Team
                {
                    Id = teamId,
                    OrganizationId = orgId,
                    Name = name,
                    Tag = tag,
                    InspiredBy = "Procedural Regional Club",
                    Region = region,
                    Tier = tier,
                    HltvPoints = CalculateInitialPoints(rep, tier),
                    VrsPoints = ruleset.HasVrsRanking ? CalculateInitialPoints(rep, tier) * 1.4 : 0.0
                };

                procOrg.TeamIds.Add(teamId);
                state.Organizations.Add(procOrg);
                state.Teams.Add(procTeam);
                seq++;
            }

            // 4. Populate historical + procedural players, staff, AI profiles, initial tournament schedule, and HLTV/VRS rankings
            PlayerWorldSeeder.PopulateInitialWorldPlayers(state, startDate, rng);
            StaffService.PopulateInitialStaff(state, rng);
            AiWorldCoordinator.EnsureAllAiProfiles(state, rng);
            TournamentCoordinator.EnsureSeasonSchedule(state, startDate, null, rng);
            RankingService.SeedInitialHistoryAndCalculate(state, startDate);

            Organization playerOrg = state.Organizations.Find(o => o.Id == state.PlayerOrgId);
            if (playerOrg != null)
            {
                FinanceService.InitializeStartingSponsors(state, playerOrg, startDate, rng);
                MediaService.PublishPost(state, playerOrg.Id, SocialPostType.CommunityInteraction, $"We're officially stepping into {ruleset.EraName}! Follow our journey #{playerOrg.Tag}.", startDate, rng);
            }

            // 5. Add initial welcome news and first scheduled calendar milestones
            state.NewsFeed.Add(new NewsItem
            {
                Id = "news_start_001",
                DateIso = startDate.ToIsoString(),
                Category = NewsCategory.World,
                Headline = $"New Era Begins: {ruleset.EraName}",
                Body = $"Competitive scene initialized with {state.Teams.Count} active teams and {state.Players.Count} players under MR{ruleset.RoundsPerHalf} rules.",
                RelatedOrgId = state.PlayerOrgId
            });

            state.ScheduledEvents.Add(new ScheduledEventRecord
            {
                Id = "evt_season_briefing",
                DateIso = startDate.AddDays(3).ToIsoString(),
                Category = CalendarEventCategory.General,
                Title = "Board & Roster Readiness Review",
                ReferenceId = state.PlayerOrgId,
                InterruptsFastForward = true
            });

            state.RngState = rng.State;
            return state;
        }

        private static Organization CreateCustomPlayerOrg(CampaignCreateConfig config, GameDate startDate, EraRuleset ruleset)
        {
            double baseBalance2025;
            int rep;
            switch (config.Difficulty)
            {
                case StartDifficulty.TycoonInvestor:
                    baseBalance2025 = 3_000_000;
                    rep = 550;
                    break;
                case StartDifficulty.ProContender:
                    baseBalance2025 = 1_200_000;
                    rep = 420;
                    break;
                case StartDifficulty.Challenger:
                    baseBalance2025 = 450_000;
                    rep = 260;
                    break;
                default:
                    baseBalance2025 = 120_000;
                    rep = 120;
                    break;
            }

            return new Organization
            {
                Id = "org_player_custom",
                Name = string.IsNullOrWhiteSpace(config.CustomOrgName) ? "Vanguard Five" : config.CustomOrgName.Trim(),
                Tag = string.IsNullOrWhiteSpace(config.CustomOrgTag) ? "V5" : config.CustomOrgTag.Trim().ToUpperInvariant(),
                InspiredBy = "Player Custom Organization",
                Region = config.CustomRegion,
                CountryCode = string.IsNullOrWhiteSpace(config.CustomCountryCode) ? "RU" : config.CustomCountryCode.Trim().ToUpperInvariant(),
                FoundedDateIso = startDate.ToIsoString(),
                LogoPresetId = config.CustomLogoPresetId ?? "logo_shield_01",
                Colors = config.CustomColors != null ? config.CustomColors.Clone() : new BrandColors(),
                Balance = Math.Round(baseBalance2025 * ruleset.EconomyScaleMultiplier, 0),
                Reputation = rep,
                FanBase = rep * 25,
                IsPlayerControlled = true
            };
        }

        private static TeamTier DifficultyToTier(StartDifficulty difficulty)
        {
            switch (difficulty)
            {
                case StartDifficulty.TycoonInvestor: return TeamTier.Tier2;
                case StartDifficulty.ProContender: return TeamTier.Tier2;
                case StartDifficulty.Challenger: return TeamTier.Tier3;
                default: return TeamTier.Amateur;
            }
        }

        private static double CalculateInitialPoints(int reputation, TeamTier tier)
        {
            double tierBonus = tier == TeamTier.Tier1 ? 150.0 : (tier == TeamTier.Tier2 ? 40.0 : 5.0);
            return Math.Round(reputation * 0.45 + tierBonus, 1);
        }

        private static EsportsRegion PickRegionForEra(IRandom rng, int year)
        {
            double roll = rng.NextDouble();
            if (year <= 2014)
            {
                if (roll < 0.50) return EsportsRegion.Europe;
                if (roll < 0.72) return EsportsRegion.CIS;
                if (roll < 0.90) return EsportsRegion.NorthAmerica;
                if (roll < 0.96) return EsportsRegion.Oceania;
                return EsportsRegion.Asia;
            }

            if (roll < 0.40) return EsportsRegion.Europe;
            if (roll < 0.62) return EsportsRegion.CIS;
            if (roll < 0.76) return EsportsRegion.NorthAmerica;
            if (roll < 0.88) return EsportsRegion.SouthAmerica;
            if (roll < 0.96) return EsportsRegion.Asia;
            return EsportsRegion.Oceania;
        }

        private static string RegionToDefaultCountry(EsportsRegion region)
        {
            switch (region)
            {
                case EsportsRegion.Europe: return "DE";
                case EsportsRegion.CIS: return "RU";
                case EsportsRegion.NorthAmerica: return "US";
                case EsportsRegion.SouthAmerica: return "BR";
                case EsportsRegion.Asia: return "CN";
                case EsportsRegion.Oceania: return "AU";
                default: return "EU";
            }
        }

        private static string MakeTag(string prefix, int seq)
        {
            string shortPrefix = prefix.Length >= 2 ? prefix.Substring(0, 2).ToUpperInvariant() : prefix.ToUpperInvariant();
            return $"{shortPrefix}{seq % 100}";
        }
    }
}
