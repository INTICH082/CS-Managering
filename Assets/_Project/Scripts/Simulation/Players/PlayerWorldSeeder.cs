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
    /// Populates initial rosters for all world teams, preserves upcoming historical prospects,
    /// and maintains a regional free-agent talent pool.
    /// </summary>
    public static class PlayerWorldSeeder
    {
        private static readonly PlayerRole[] CoreFiveRoles =
        {
            PlayerRole.IGL,
            PlayerRole.AWPer,
            PlayerRole.EntryFragger,
            PlayerRole.Support,
            PlayerRole.Rifler
        };

        public static void PopulateInitialWorldPlayers(WorldState state, GameDate startDate, IRandom rng)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));

            var teamsByOrgId = new Dictionary<string, Team>(StringComparer.Ordinal);
            for (int i = 0; i < state.Teams.Count; i++)
            {
                Team team = state.Teams[i];
                if (!string.IsNullOrEmpty(team.OrganizationId) && !teamsByOrgId.ContainsKey(team.OrganizationId))
                {
                    teamsByOrgId[team.OrganizationId] = team;
                }
            }

            // 1. Place historical players whose DebutYear <= startDate.Year
            // Sort by DebutYear descending so modern campaign starts get contemporary lineups on clubs first,
            // while classic starts (where modern stars aren't active yet) naturally get classic lineups.
            var historical = new List<HistoricalPlayerTemplate>(HistoricalPlayerCatalog.GetAllTemplates());
            historical.Sort((a, b) => b.DebutYear.CompareTo(a.DebutYear));

            for (int i = 0; i < historical.Count; i++)
            {
                HistoricalPlayerTemplate tpl = historical[i];
                if (tpl.DebutYear > startDate.Year)
                {
                    continue;
                }

                int ageAtStart = startDate.CalculateAge(GameDate.Parse(tpl.BirthDateIso));
                if (ageAtStart >= 36 && tpl.LongevityFactor < 1.30f)
                {
                    state.SpawnedHistoricalPlayerIds.Add(tpl.TemplateId);
                    continue;
                }

                Player player = PlayerFactory.CreateFromHistoricalTemplate(tpl, startDate, state.ActiveRuleset, rng);
                state.SpawnedHistoricalPlayerIds.Add(tpl.TemplateId);

                if (!string.IsNullOrEmpty(tpl.PreferredOrgTemplateId) &&
                    teamsByOrgId.TryGetValue(tpl.PreferredOrgTemplateId, out Team preferredTeam))
                {
                    if (preferredTeam.StarterSlots.Count < 5)
                    {
                        AddPlayerToTeam(player, preferredTeam, tpl.PrimaryRole, RosterStatus.Starter, startDate, state, rng);
                    }
                    else
                    {
                        bool needsIgl = (tpl.PrimaryRole == PlayerRole.IGL || tpl.SecondaryRole == PlayerRole.IGL) &&
                                        !preferredTeam.StarterSlots.Exists(s => s.AssignedRole == PlayerRole.IGL);
                        bool needsAwp = (tpl.PrimaryRole == PlayerRole.AWPer || tpl.SecondaryRole == PlayerRole.AWPer) &&
                                        !preferredTeam.StarterSlots.Exists(s => s.AssignedRole == PlayerRole.AWPer);

                        if (needsIgl || needsAwp || (preferredTeam.RosterPlayerIds.Count < 6 && preferredTeam.Tier <= TeamTier.Tier2))
                        {
                            AddPlayerToTeam(player, preferredTeam, tpl.PrimaryRole, RosterStatus.Bench, startDate, state, rng);
                        }
                    }
                }

                state.Players.Add(player);
            }

            // 1b. Ensure any historical team with bench players promotes a missing IGL or AWPer into StarterSlots
            for (int i = 0; i < state.Teams.Count; i++)
            {
                EnsureCoreRolesFromBench(state, state.Teams[i]);
            }

            // 2. Fill every team up to 5 role-balanced starters + optional 6th sub for Tier1/Tier2
            int procCounter = 1;
            for (int i = 0; i < state.Teams.Count; i++)
            {
                Team team = state.Teams[i];
                var missingRoles = FindMissingCoreRoles(team);

                for (int r = 0; r < missingRoles.Count; r++)
                {
                    if (team.StarterSlots.Count >= 5) break;

                    PlayerRole role = missingRoles[r];
                    (float minSkill, float maxSkill) = SkillRangeForTier(team.Tier);
                    float skill = rng.Range(minSkill, maxSkill);
                    int age = rng.Range(17, 27);
                    float potential = PlayerFactory.ClampStat(skill + (age <= 21 ? rng.Range(4f, 16f) : rng.Range(0f, 5f)));

                    string pid = $"ply_proc_{procCounter:D5}";
                    procCounter++;

                    Player p = PlayerFactory.CreateProceduralPlayer(
                        pid,
                        team.Region,
                        skill,
                        potential,
                        startDate,
                        state.ActiveRuleset,
                        rng,
                        role,
                        age);

                    AddPlayerToTeam(p, team, role, RosterStatus.Starter, startDate, state, rng);
                    state.Players.Add(p);
                }

                // Initialize team map comforts across active pool
                InitializeMapComforts(team, state.ActiveRuleset.ActiveMapPool, rng);
            }

            // 3. Ensure a vibrant Free Agent / Young Talent pool
            int freeAgentTarget = Math.Max(40, state.Teams.Count / 2);
            for (int i = 0; i < freeAgentTarget; i++)
            {
                PlayerRole role = CoreFiveRoles[rng.NextInt(CoreFiveRoles.Length)];
                int age = rng.Range(16, 29);
                float skill = rng.Range(46f, 75f);
                float potential = PlayerFactory.ClampStat(skill + (age <= 20 ? rng.Range(8f, 24f) : rng.Range(1f, 8f)));

                var regions = (Domain.Common.EsportsRegion[])Enum.GetValues(typeof(Domain.Common.EsportsRegion));
                var region = regions[rng.NextInt(regions.Length)];

                string pid = $"ply_fa_{procCounter:D5}";
                procCounter++;

                Player fa = PlayerFactory.CreateProceduralPlayer(
                    pid,
                    region,
                    skill,
                    potential,
                    startDate,
                    state.ActiveRuleset,
                    rng,
                    role,
                    age);

                state.Players.Add(fa);
            }
        }

        public static int SpawnDueHistoricalProspects(WorldState state, GameDate currentDate, IRandom rng)
        {
            int spawned = 0;
            var spawnedSet = new HashSet<string>(state.SpawnedHistoricalPlayerIds, StringComparer.Ordinal);
            IReadOnlyList<HistoricalPlayerTemplate> templates = HistoricalPlayerCatalog.GetAllTemplates();

            for (int i = 0; i < templates.Count; i++)
            {
                HistoricalPlayerTemplate tpl = templates[i];
                if (spawnedSet.Contains(tpl.TemplateId) || tpl.DebutYear > currentDate.Year)
                {
                    continue;
                }

                Player prospect = PlayerFactory.CreateFromHistoricalTemplate(tpl, currentDate, state.ActiveRuleset, rng);
                state.Players.Add(prospect);
                state.SpawnedHistoricalPlayerIds.Add(tpl.TemplateId);
                spawnedSet.Add(tpl.TemplateId);
                spawned++;

                state.NewsFeed.Insert(0, new NewsItem
                {
                    Id = "news_prospect_" + tpl.TemplateId,
                    DateIso = currentDate.ToIsoString(),
                    Category = NewsCategory.World,
                    Headline = $"Rising Talent Enters Pro Circuit: {prospect.Nickname}",
                    Body = $"{prospect.FullName} ({prospect.PrimaryRole}, inspired by {prospect.InspiredBy}) has entered the free agent talent pool.",
                    RelatedOrgId = string.Empty
                });
            }

            return spawned;
        }

        private static void AddPlayerToTeam(
            Player player,
            Team team,
            PlayerRole assignedRole,
            RosterStatus status,
            GameDate currentDate,
            WorldState state,
            IRandom rng)
        {
            PlayerFactory.AssignContract(player, team.OrganizationId, team.Id, status, currentDate, state.ActiveRuleset, rng);
            player.CareerHistory.Add(new CareerHistoryEntry
            {
                TeamName = team.Name,
                OrganizationId = team.OrganizationId,
                FromYear = currentDate.Year,
                ToYear = 0,
                Role = assignedRole,
                MapsPlayed = 0,
                AverageRating = 1.00f
            });

            team.RosterPlayerIds.Add(player.Id);
            if (status == RosterStatus.Starter)
            {
                team.StarterSlots.Add(new TeamRoleSlot
                {
                    PlayerId = player.Id,
                    AssignedRole = assignedRole
                });
            }
        }

        private static void EnsureCoreRolesFromBench(WorldState state, Team team)
        {
            if (team == null || team.StarterSlots.Count == 0 || team.RosterPlayerIds.Count <= team.StarterSlots.Count)
            {
                return;
            }

            PlayerRole[] required = { PlayerRole.IGL, PlayerRole.AWPer };
            for (int r = 0; r < required.Length; r++)
            {
                PlayerRole need = required[r];
                bool hasRole = team.StarterSlots.Exists(s => s.AssignedRole == need);
                if (hasRole) continue;

                Player benchCandidate = null;
                for (int p = 0; p < team.RosterPlayerIds.Count; p++)
                {
                    string pid = team.RosterPlayerIds[p];
                    if (team.StarterSlots.Exists(s => s.PlayerId == pid)) continue;
                    Player candidate = state.Players.Find(x => x.Id == pid);
                    if (candidate != null && (candidate.PrimaryRole == need || candidate.SecondaryRole == need))
                    {
                        benchCandidate = candidate;
                        break;
                    }
                }

                if (benchCandidate == null)
                {
                    // Fallback: check if an existing non-essential starter has secondary proficiency for the missing role
                    for (int s = 0; s < team.StarterSlots.Count; s++)
                    {
                        PlayerRole curRole = team.StarterSlots[s].AssignedRole;
                        if (curRole == PlayerRole.IGL || curRole == PlayerRole.AWPer) continue;
                        Player starter = state.Players.Find(x => x.Id == team.StarterSlots[s].PlayerId);
                        if (starter != null && (starter.PrimaryRole == need || starter.SecondaryRole == need))
                        {
                            team.StarterSlots[s].AssignedRole = need;
                            break;
                        }
                    }
                    continue;
                }

                // Swap out a starter whose role is duplicated or non-IGL/AWPer
                int swapIdx = -1;
                for (int s = team.StarterSlots.Count - 1; s >= 0; s--)
                {
                    PlayerRole role = team.StarterSlots[s].AssignedRole;
                    if (role != PlayerRole.IGL && role != PlayerRole.AWPer)
                    {
                        swapIdx = s;
                        break;
                    }
                }

                if (swapIdx >= 0)
                {
                    string demotedId = team.StarterSlots[swapIdx].PlayerId;
                    Player demoted = state.Players.Find(x => x.Id == demotedId);
                    if (demoted != null) demoted.Status = RosterStatus.Bench;

                    benchCandidate.Status = RosterStatus.Starter;
                    team.StarterSlots[swapIdx] = new TeamRoleSlot
                    {
                        PlayerId = benchCandidate.Id,
                        AssignedRole = need
                    };
                }
            }
        }

        private static List<PlayerRole> FindMissingCoreRoles(Team team)
        {
            var missing = new List<PlayerRole>(CoreFiveRoles);
            for (int i = 0; i < team.StarterSlots.Count; i++)
            {
                missing.Remove(team.StarterSlots[i].AssignedRole);
            }

            // If team already has 5 starters via duplicates, trim
            while (missing.Count + team.StarterSlots.Count > 5 && missing.Count > 0)
            {
                missing.RemoveAt(missing.Count - 1);
            }

            while (missing.Count + team.StarterSlots.Count < 5)
            {
                missing.Add(PlayerRole.Rifler);
            }

            return missing;
        }

        private static (float Min, float Max) SkillRangeForTier(TeamTier tier)
        {
            switch (tier)
            {
                case TeamTier.Tier1: return (72f, 86f);
                case TeamTier.Tier2: return (62f, 76f);
                case TeamTier.Tier3: return (52f, 66f);
                default: return (42f, 58f);
            }
        }

        private static void InitializeMapComforts(Team team, List<string> activePool, IRandom rng)
        {
            if (activePool == null) return;
            for (int i = 0; i < activePool.Count; i++)
            {
                team.MapComforts.Add(new MapComfortEntry
                {
                    MapId = activePool[i],
                    Comfort = rng.Range(45f, 82f)
                });
            }
        }
    }
}
