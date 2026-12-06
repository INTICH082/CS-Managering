using System;
using System.Collections.Generic;
using CSManager.Core.Random;
using CSManager.Core.Time;
using CSManager.Domain.AI;
using CSManager.Domain.Common;
using CSManager.Domain.Competitions;
using CSManager.Domain.Organization;
using CSManager.Domain.Players;
using CSManager.Domain.Staff;
using CSManager.Domain.Transfers;
using CSManager.Domain.World;
using CSManager.Simulation.Competitions;
using CSManager.Simulation.Players;
using CSManager.Simulation.Staff;
using CSManager.Simulation.Transfers;

namespace CSManager.Simulation.AI
{
    /// <summary>
    /// Autonomous multi-level world AI coordinator.
    /// Manages AI organization finances, background scene competition (LOD Tier 2),
    /// Utility AI roster/staff decisions with memory feedback, and historical scene expansion.
    /// </summary>
    public static class AiWorldCoordinator
    {
        private static readonly PlayerRole[] CoreFiveRoles =
        {
            PlayerRole.IGL,
            PlayerRole.AWPer,
            PlayerRole.EntryFragger,
            PlayerRole.Support,
            PlayerRole.Rifler
        };

        public static void EnsureAllAiProfiles(WorldState state, IRandom rng)
        {
            if (state?.Organizations == null) return;
            for (int i = 0; i < state.Organizations.Count; i++)
            {
                Organization org = state.Organizations[i];
                if (!org.IsPlayerControlled && org.AiProfile == null)
                {
                    org.AiProfile = AiProfileFactory.CreateForOrganization(org, rng);
                }
            }
        }

        public static void ProcessDay(WorldState state, GameDate currentDate, IRandom rng)
        {
            if (state?.Organizations == null || state.Teams == null) return;

            EnsureAllAiProfiles(state, rng);

            // 1. Monthly economy settlement, historical/procedural growth, and academy prospect intake
            if (currentDate.Day == 1)
            {
                ProcessMonthlyAiFinances(state, currentDate);
                ExpandSceneToTargetCount(state, currentDate, rng);
                ReplenishFreeAgentPoolIfLow(state, currentDate, rng);
                GraduateAiAcademyProspects(state, currentDate, rng);
            }

            // 2. Weekly background LOD Tier 2 competition matches (every Saturday)
            if (currentDate.DayOfWeek == DayOfWeek.Saturday)
            {
                SimulateWeeklyBackgroundMatches(state, rng);
            }

            // 3. Emergency roster repair for any AI team below 5 starters
            RepairIncompleteAiRosters(state, currentDate, rng);

            // 4. Staggered daily Utility AI slice (~1/14th of AI orgs per day for smooth O(N/14) perf)
            int sliceOffset = Math.Abs(currentDate.DayOfYear) % 14;
            for (int i = sliceOffset; i < state.Organizations.Count; i += 14)
            {
                Organization org = state.Organizations[i];
                if (org.IsPlayerControlled || org.AiProfile == null || org.TeamIds.Count == 0) continue;

                EvaluatePastDecisions(state, org, currentDate);
                RunOrganizationUtilityDecision(state, org, currentDate, rng);
            }
        }

        private static void ProcessMonthlyAiFinances(WorldState state, GameDate currentDate)
        {
            var salaryByOrg = new Dictionary<string, double>(StringComparer.Ordinal);
            for (int i = 0; i < state.Players.Count; i++)
            {
                Player p = state.Players[i];
                if (!string.IsNullOrEmpty(p.OrganizationId) && p.Contract != null)
                {
                    salaryByOrg.TryGetValue(p.OrganizationId, out double cur);
                    salaryByOrg[p.OrganizationId] = cur + p.Contract.MonthlySalary;
                }
            }

            for (int i = 0; i < state.StaffMembers.Count; i++)
            {
                StaffMember s = state.StaffMembers[i];
                if (!string.IsNullOrEmpty(s.OrganizationId))
                {
                    salaryByOrg.TryGetValue(s.OrganizationId, out double cur);
                    salaryByOrg[s.OrganizationId] = cur + s.MonthlySalary;
                }
            }

            float eraScale = state.ActiveRuleset != null ? state.ActiveRuleset.EconomyScaleMultiplier : 1f;

            for (int i = 0; i < state.Organizations.Count; i++)
            {
                Organization org = state.Organizations[i];
                if (org.IsPlayerControlled || org.AiProfile == null) continue;

                salaryByOrg.TryGetValue(org.Id, out double monthlyPayroll);

                // Baseline sponsor + commercial + prize income proportional to reputation & fan base
                double sponsorIncome = (4500.0 + Math.Pow(org.Reputation, 1.48) * 3.8 + org.FanBase * 0.14) * eraScale;
                double net = sponsorIncome - monthlyPayroll;
                org.Balance += Math.Round(net, 0);

                // Prevent runaway negative bankruptcy spirals while preserving frugal behavior
                if (org.Balance < monthlyPayroll * 1.5)
                {
                    org.AiProfile.FinancialStrategy = AiFinancialStrategy.FrugalSurvival;
                    if (org.Balance < 0)
                    {
                        // Emergency investor bailout / restructuring at reputation cost
                        org.Balance = Math.Max(5000.0, monthlyPayroll * 2.0);
                        org.Reputation = Math.Max(50, org.Reputation - 25);
                        org.AiProfile.Memory.Add(new AiDecisionMemoryEntry
                        {
                            DateIso = currentDate.ToIsoString(),
                            DecisionType = "BudgetCut",
                            Summary = "Emergency restructuring due to cash deficit.",
                            Outcome = AiDecisionOutcome.Failure
                        });
                    }
                }
                else if (org.Balance > monthlyPayroll * 10.0 && org.AiProfile.Ambition >= 70)
                {
                    org.AiProfile.FinancialStrategy = AiFinancialStrategy.AggressiveGrowth;
                }
                else
                {
                    org.AiProfile.FinancialStrategy = AiFinancialStrategy.Sustainable;
                }
            }
        }

        private static void SimulateWeeklyBackgroundMatches(WorldState state, IRandom rng)
        {
            var orgMap = new Dictionary<string, Organization>(state.Organizations.Count, StringComparer.Ordinal);
            for (int i = 0; i < state.Organizations.Count; i++)
            {
                orgMap[state.Organizations[i].Id] = state.Organizations[i];
            }

            // Build lightweight team rating cache for O(N) fast LOD Tier 2 simulation
            var playersById = new Dictionary<string, Player>(state.Players.Count, StringComparer.Ordinal);
            for (int i = 0; i < state.Players.Count; i++)
            {
                playersById[state.Players[i].Id] = state.Players[i];
            }

            var activeTeams = new List<(Team Team, float Rating)>(state.Teams.Count);
            for (int i = 0; i < state.Teams.Count; i++)
            {
                Team t = state.Teams[i];
                if (t.StarterSlots.Count < 5) continue;

                float sum = 0f;
                int count = 0;
                for (int s = 0; s < t.StarterSlots.Count; s++)
                {
                    if (playersById.TryGetValue(t.StarterSlots[s].PlayerId, out Player p))
                    {
                        sum += PlayerRatingCalculator.CalculateRoleRating(p.Gameplay, p.Mental, p.Roles, t.StarterSlots[s].AssignedRole);
                        count++;
                    }
                }

                float rating = count > 0 ? (sum / count) + (t.TeamSynergy - 50f) * 0.08f : 40f;
                activeTeams.Add((t, rating));
            }

            // Sort by HLTV points so teams play realistic tier-appropriate opponents
            activeTeams.Sort((a, b) => b.Team.HltvPoints.CompareTo(a.Team.HltvPoints));

            GameDate matchDate = GameDate.Parse(state.CurrentDateIso);
            for (int i = 0; i + 1 < activeTeams.Count; i += 2)
            {
                // Skip player's own team in background auto-matches so player plays their own matches
                if (orgMap.TryGetValue(activeTeams[i].Team.OrganizationId, out Organization orgA) && orgA.IsPlayerControlled) continue;
                if (orgMap.TryGetValue(activeTeams[i + 1].Team.OrganizationId, out Organization orgB) && orgB.IsPlayerControlled) continue;

                // Simulate ~60% of pairings each week for natural cadence
                if (!rng.Chance(0.60)) continue;

                Team tA = activeTeams[i].Team;
                Team tB = activeTeams[i + 1].Team;
                float rA = activeTeams[i].Rating;
                float rB = activeTeams[i + 1].Rating;

                double winProbA = 1.0 / (1.0 + Math.Exp(-(rA - rB) * 0.14));
                bool aWon = rng.Chance(winProbA);

                Team winner = aWon ? tA : tB;
                Team loser = aWon ? tB : tA;

                bool isLanMatch = winner.Tier == TeamTier.Tier1 && loser.Tier == TeamTier.Tier1 && rng.Chance(0.35);
                TournamentTier bgTier = winner.Tier == TeamTier.Tier1 ? TournamentTier.LanEvent : TournamentTier.OnlineLeague;
                RankingService.RecordMatch(state, matchDate, winner, loser, isLanMatch, bgTier, prizePool: 0, recalculateNow: false);

                winner.TeamSynergy = Math.Min(100f, winner.TeamSynergy + 0.35f);
                loser.TeamSynergy = Math.Max(25f, loser.TeamSynergy - 0.25f);

                if (orgMap.TryGetValue(winner.OrganizationId, out Organization winOrg) && winOrg.AiProfile != null)
                {
                    winOrg.AiProfile.ConsecutivePoorWeeks = 0;
                    winOrg.AiProfile.RosterConfidence = Math.Min(99f, winOrg.AiProfile.RosterConfidence + 3.5f);
                    winOrg.Reputation = Math.Min(990, winOrg.Reputation + 1);
                }

                if (orgMap.TryGetValue(loser.OrganizationId, out Organization loseOrg) && loseOrg.AiProfile != null)
                {
                    loseOrg.AiProfile.ConsecutivePoorWeeks++;
                    loseOrg.AiProfile.RosterConfidence = Math.Max(10f, loseOrg.AiProfile.RosterConfidence - 4.5f);
                }
            }
        }

        private static void RepairIncompleteAiRosters(WorldState state, GameDate currentDate, IRandom rng)
        {
            var freeAgents = new List<Player>();
            bool freeAgentListBuilt = false;

            for (int t = 0; t < state.Teams.Count; t++)
            {
                Team team = state.Teams[t];
                if (team.StarterSlots.Count >= 5) continue;

                Organization org = state.Organizations.Find(o => string.Equals(o.Id, team.OrganizationId, StringComparison.Ordinal));
                if (org == null || org.IsPlayerControlled) continue;

                if (!freeAgentListBuilt)
                {
                    freeAgents = TeamRosterService.GetFreeAgents(state, 150);
                    freeAgentListBuilt = true;
                }

                for (int attempt = 0; attempt < 10 && team.StarterSlots.Count < 5; attempt++)
                {
                    PlayerRole missingRole = PickMissingRole(team);
                    Player bestCandidate = FindBestFreeAgentForRole(freeAgents, missingRole, org.Region, org.AiProfile);

                    bool filled = false;
                    if (bestCandidate != null)
                    {
                        freeAgents.Remove(bestCandidate);
                        double salary = TransferService.EstimateExpectedSalary(bestCandidate, org, state);
                        TransferActionResult res = TransferService.SignFreeAgent(state, org.Id, team.Id, bestCandidate.Id, missingRole, salary, 2, currentDate, rng);
                        filled = res.Success;
                    }

                    if (!filled)
                    {
                        // Emergency academy/local call-up (always succeeds without upfront balance block)
                        float skill = rng.Range(46f, 62f);
                        Player callup = PlayerFactory.CreateProceduralPlayer(
                            $"ply_ai_{Guid.NewGuid().ToString("N").Substring(0, 8)}",
                            org.Region,
                            skill,
                            skill + 14f,
                            currentDate,
                            state.ActiveRuleset,
                            rng,
                            missingRole,
                            rng.Range(17, 22));
                        PlayerFactory.AssignContract(callup, org.Id, team.Id, RosterStatus.Starter, currentDate, state.ActiveRuleset, rng);
                        team.RosterPlayerIds.Add(callup.Id);
                        team.StarterSlots.Add(new TeamRoleSlot { PlayerId = callup.Id, AssignedRole = missingRole });
                        state.Players.Add(callup);
                    }
                }
            }
        }

        private static void EvaluatePastDecisions(WorldState state, Organization org, GameDate currentDate)
        {
            AiOrganizationProfile profile = org.AiProfile;
            Team team = state.Teams.Find(t => string.Equals(t.Id, org.TeamIds[0], StringComparison.Ordinal));
            if (team == null || profile.Memory == null) return;

            for (int i = 0; i < profile.Memory.Count; i++)
            {
                AiDecisionMemoryEntry entry = profile.Memory[i];
                if (entry.Outcome != AiDecisionOutcome.Pending) continue;

                GameDate decisionDate = GameDate.Parse(entry.DateIso);
                if (decisionDate.DaysUntil(currentDate) < 45) continue;

                if (team.HltvPoints >= entry.RankingPointsAtDecision)
                {
                    entry.Outcome = AiDecisionOutcome.Success;
                    profile.RosterConfidence = Math.Min(90f, profile.RosterConfidence + 8f);
                }
                else
                {
                    entry.Outcome = AiDecisionOutcome.Failure;
                    profile.RosterConfidence = Math.Max(20f, profile.RosterConfidence - 8f);
                    // Adapt policy if previous philosophy failed repeatedly
                    if (profile.TransferPolicy == AiTransferPolicy.BuySuperstars)
                    {
                        profile.TransferPolicy = AiTransferPolicy.DevelopYouth;
                    }
                    else if (profile.TransferPolicy == AiTransferPolicy.Balanced && profile.RiskTolerance < 70)
                    {
                        profile.RiskTolerance += 10;
                    }
                }
            }
        }

        private static void RunOrganizationUtilityDecision(WorldState state, Organization org, GameDate currentDate, IRandom rng)
        {
            AiOrganizationProfile profile = org.AiProfile;
            Team team = state.Teams.Find(t => string.Equals(t.Id, org.TeamIds[0], StringComparison.Ordinal));
            if (team == null) return;

            // Cooldown between major roster moves (at least 30 days)
            if (!string.IsNullOrEmpty(profile.LastMajorMoveDateIso))
            {
                GameDate lastMove = GameDate.Parse(profile.LastMajorMoveDateIso);
                if (lastMove.DaysUntil(currentDate) < 30) return;
            }

            // 1. Coach change if prolonged slump
            if (profile.ConsecutivePoorWeeks >= 4 && profile.FinancialStrategy != AiFinancialStrategy.FrugalSurvival)
            {
                List<StaffMember> freeCoaches = StaffService.GetFreeAgentStaff(state, StaffRole.HeadCoach);
                if (freeCoaches.Count > 0 && org.Balance > freeCoaches[0].MonthlySalary * 3)
                {
                    List<StaffMember> currentStaff = StaffService.GetOrganizationStaff(state, org.Id);
                    StaffMember currentCoach = currentStaff.Find(s => s.Role == StaffRole.HeadCoach);

                    if (currentCoach == null || freeCoaches[0].Skill > currentCoach.Skill + 6f)
                    {
                        if (currentCoach != null)
                        {
                            StaffService.FireStaff(state, org.Id, currentCoach.Id);
                        }
                        if (StaffService.HireStaff(state, org.Id, freeCoaches[0].Id, out _))
                        {
                            profile.ConsecutivePoorWeeks = 1;
                            profile.LastMajorMoveDateIso = currentDate.ToIsoString();
                            profile.Memory.Add(new AiDecisionMemoryEntry
                            {
                                DateIso = currentDate.ToIsoString(),
                                DecisionType = "CoachChange",
                                Summary = $"Hired Head Coach {freeCoaches[0].FullName}",
                                RankingPointsAtDecision = team.HltvPoints,
                                Outcome = AiDecisionOutcome.Pending
                            });
                            return;
                        }
                    }
                }
            }

            // 2. Roster upgrade evaluation when confidence drops
            bool wantsUpgrade = profile.RosterConfidence < 48f || profile.ConsecutivePoorWeeks >= 3;
            if (!wantsUpgrade || team.StarterSlots.Count < 5) return;

            // Find weakest starter slot
            TeamRoleSlot weakestSlot = null;
            Player weakestPlayer = null;
            float weakestScore = float.MaxValue;

            for (int i = 0; i < team.StarterSlots.Count; i++)
            {
                TeamRoleSlot slot = team.StarterSlots[i];
                Player p = state.Players.Find(x => string.Equals(x.Id, slot.PlayerId, StringComparison.Ordinal));
                if (p == null) continue;

                float r = PlayerRatingCalculator.CalculateRoleRating(p.Gameplay, p.Mental, p.Roles, slot.AssignedRole);
                if (r < weakestScore)
                {
                    weakestScore = r;
                    weakestSlot = slot;
                    weakestPlayer = p;
                }
            }

            if (weakestSlot == null || weakestPlayer == null) return;

            // Score candidate upgrades using Utility AI
            Player bestCandidate = null;
            float bestUtility = 0f;
            bool requiresBuyout = false;

            for (int i = 0; i < state.Players.Count; i++)
            {
                Player cand = state.Players[i];
                if (cand.Status == RosterStatus.Retired || string.Equals(cand.OrganizationId, org.Id, StringComparison.Ordinal)) continue;

                bool isFree = cand.Status == RosterStatus.FreeAgent;
                if (!isFree && !cand.IsTransferListed && profile.TransferPolicy != AiTransferPolicy.BuySuperstars) continue;

                double estFee = isFree ? 0.0 : (cand.Contract?.BuyoutClause ?? cand.MarketValue * 1.3);
                double estSal = TransferService.EstimateExpectedSalary(cand, org, state);
                if (org.Balance < estFee + estSal * 2.0) continue;
                if (profile.FinancialStrategy == AiFinancialStrategy.FrugalSurvival && estFee > 0) continue;

                float candRoleRating = PlayerRatingCalculator.CalculateRoleRating(cand.Gameplay, cand.Mental, cand.Roles, weakestSlot.AssignedRole);
                float skillGain = candRoleRating - weakestScore;
                int candAge = currentDate.CalculateAge(GameDate.Parse(cand.BirthDateIso));
                bool isYouthProject = profile.TransferPolicy == AiTransferPolicy.DevelopYouth && candAge <= 20 && cand.Potential >= weakestScore + 8f;
                if (skillGain < 2.5f && !isYouthProject) continue;

                float policyBonus = 0f;
                if (profile.TransferPolicy == AiTransferPolicy.DevelopYouth && candAge <= 20) policyBonus += (cand.Potential - candRoleRating) * 0.65f;
                if (profile.PreferRegionalTalent && cand.Region == org.Region) policyBonus += 4.0f;

                float costPenalty = (float)(estFee / Math.Max(1.0, org.Balance)) * 18f;
                float utility = skillGain * 1.4f + policyBonus - costPenalty;

                if (utility > bestUtility)
                {
                    bestUtility = utility;
                    bestCandidate = cand;
                    requiresBuyout = !isFree;
                }
            }

            if (bestCandidate == null || bestUtility < 4.5f) return;

            // Bench/release the weakest player, then sign/buy the upgrade
            TransferService.ReleasePlayer(state, org.Id, weakestPlayer.Id, currentDate);
            double offeredSal = TransferService.EstimateExpectedSalary(bestCandidate, org, state);
            TransferActionResult res;

            if (!requiresBuyout)
            {
                res = TransferService.SignFreeAgent(state, org.Id, team.Id, bestCandidate.Id, weakestSlot.AssignedRole, offeredSal, 2, currentDate, rng);
            }
            else
            {
                double fee = bestCandidate.Contract?.BuyoutClause ?? bestCandidate.MarketValue * 1.3;
                res = TransferService.MakeTransferOffer(state, org.Id, team.Id, bestCandidate.Id, fee, offeredSal, 2, weakestSlot.AssignedRole, currentDate, rng);
            }

            if (res.Success)
            {
                profile.RosterConfidence = 68f;
                profile.ConsecutivePoorWeeks = 0;
                profile.LastMajorMoveDateIso = currentDate.ToIsoString();
                profile.Memory.Add(new AiDecisionMemoryEntry
                {
                    DateIso = currentDate.ToIsoString(),
                    DecisionType = "RosterChange",
                    Summary = $"Replaced {weakestPlayer.Nickname} with {bestCandidate.Nickname} ({weakestSlot.AssignedRole})",
                    RankingPointsAtDecision = team.HltvPoints,
                    Outcome = AiDecisionOutcome.Pending
                });
            }
            else
            {
                // Restore released slot safely if transfer negotiation fell through
                TransferService.SignFreeAgent(state, org.Id, team.Id, weakestPlayer.Id, weakestSlot.AssignedRole, TransferService.EstimateExpectedSalary(weakestPlayer, org, state), 1, currentDate, rng);
            }
        }

        private static void ExpandSceneToTargetCount(WorldState state, GameDate currentDate, IRandom rng)
        {
            if (state.ActiveRuleset == null) return;
            int target = state.ActiveRuleset.TargetWorldTeamCount;
            if (state.Teams.Count >= target) return;

            var existingIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < state.Organizations.Count; i++) existingIds.Add(state.Organizations[i].Id);

            // Activate historical organizations whose ActiveFromYear has arrived
            IReadOnlyList<HistoricalOrgTemplate> templates = HistoricalOrgCatalog.GetAllTemplates();
            for (int i = 0; i < templates.Count && state.Teams.Count < target; i++)
            {
                HistoricalOrgTemplate t = templates[i];
                if (t.ActiveFromYear > currentDate.Year || existingIds.Contains(t.TemplateId)) continue;

                var org = new Organization
                {
                    Id = t.TemplateId,
                    Name = t.Name,
                    Tag = t.Tag,
                    InspiredBy = t.InspiredBy,
                    Region = t.Region,
                    CountryCode = t.CountryCode,
                    FoundedDateIso = currentDate.ToIsoString(),
                    LogoPresetId = "logo_" + t.TemplateId,
                    Colors = t.Colors.Clone(),
                    Balance = Math.Round(t.BaseBalance2025 * state.ActiveRuleset.EconomyScaleMultiplier, 0),
                    Reputation = t.BaseReputation,
                    FanBase = t.BaseReputation * 100
                };
                org.AiProfile = AiProfileFactory.CreateForOrganization(org, rng);

                var team = new Team
                {
                    Id = "team_" + t.TemplateId,
                    OrganizationId = org.Id,
                    Name = org.Name,
                    Tag = org.Tag,
                    InspiredBy = t.InspiredBy,
                    Region = org.Region,
                    Tier = t.Tier,
                    HltvPoints = t.BaseReputation * 0.4,
                    VrsPoints = state.ActiveRuleset.HasVrsRanking ? t.BaseReputation * 0.6 : 0.0
                };

                org.TeamIds.Add(team.Id);
                state.Organizations.Add(org);
                state.Teams.Add(team);
                existingIds.Add(org.Id);

                SeedNewTeamRoster(state, team, currentDate, rng);
            }

            // Spawn new procedural regional organizations as esports grows toward TargetWorldTeamCount
            int monthlyExpansionCap = 25;
            int added = 0;
            var regions = (EsportsRegion[])Enum.GetValues(typeof(EsportsRegion));
            while (state.Teams.Count < target && added < monthlyExpansionCap)
            {
                added++;
                EsportsRegion region = regions[rng.NextInt(regions.Length)];
                TeamTier tier = rng.Chance(0.20) ? TeamTier.Tier2 : (rng.Chance(0.65) ? TeamTier.Tier3 : TeamTier.Amateur);
                int rep = tier == TeamTier.Tier2 ? rng.Range(420, 620) : (tier == TeamTier.Tier3 ? rng.Range(220, 400) : rng.Range(90, 220));
                int seq = state.Teams.Count + 1;
                string suffix = Guid.NewGuid().ToString("N").Substring(0, 4).ToUpperInvariant();
                string orgId = $"org_exp_{seq:D4}_{suffix}";
                string teamId = $"team_exp_{seq:D4}_{suffix}";
                string name = $"{region} Rising #{seq}";
                string tag = $"R{seq % 1000}";

                var org = new Organization
                {
                    Id = orgId,
                    Name = name,
                    Tag = tag,
                    InspiredBy = "Procedural Expansion Club",
                    Region = region,
                    CountryCode = region.ToString().Substring(0, 2).ToUpperInvariant(),
                    FoundedDateIso = currentDate.ToIsoString(),
                    LogoPresetId = "logo_generic",
                    Colors = new BrandColors("#64748B", "#0F172A", "#F8FAFC"),
                    Balance = Math.Round(rng.Range(35_000, 350_000) * state.ActiveRuleset.EconomyScaleMultiplier, 0),
                    Reputation = rep,
                    FanBase = rep * 30
                };
                org.AiProfile = AiProfileFactory.CreateForOrganization(org, rng);

                var team = new Team
                {
                    Id = teamId,
                    OrganizationId = orgId,
                    Name = name,
                    Tag = tag,
                    InspiredBy = "Procedural Expansion Club",
                    Region = region,
                    Tier = tier,
                    HltvPoints = rep * 0.35,
                    VrsPoints = state.ActiveRuleset.HasVrsRanking ? rep * 0.55 : 0.0
                };

                org.TeamIds.Add(teamId);
                state.Organizations.Add(org);
                state.Teams.Add(team);
                SeedNewTeamRoster(state, team, currentDate, rng);
            }
        }

        private static void SeedNewTeamRoster(WorldState state, Team team, GameDate currentDate, IRandom rng)
        {
            for (int r = 0; r < CoreFiveRoles.Length; r++)
            {
                float skill = team.Tier == TeamTier.Tier1 ? rng.Range(70f, 82f) : rng.Range(56f, 70f);
                int age = rng.Range(17, 25);
                Player p = PlayerFactory.CreateProceduralPlayer(
                    $"ply_exp_{Guid.NewGuid().ToString("N").Substring(0, 8)}",
                    team.Region,
                    skill,
                    PlayerFactory.ClampStat(skill + rng.Range(5f, 16f)),
                    currentDate,
                    state.ActiveRuleset,
                    rng,
                    CoreFiveRoles[r],
                    age);

                PlayerFactory.AssignContract(p, team.OrganizationId, team.Id, RosterStatus.Starter, currentDate, state.ActiveRuleset, rng);
                team.RosterPlayerIds.Add(p.Id);
                team.StarterSlots.Add(new TeamRoleSlot { PlayerId = p.Id, AssignedRole = CoreFiveRoles[r] });
                state.Players.Add(p);
            }
        }

        private static void ReplenishFreeAgentPoolIfLow(WorldState state, GameDate currentDate, IRandom rng)
        {
            int faCount = 0;
            for (int i = 0; i < state.Players.Count; i++)
            {
                if (state.Players[i].Status == RosterStatus.FreeAgent) faCount++;
            }

            int needed = Math.Max(0, 35 - faCount);
            var regions = (EsportsRegion[])Enum.GetValues(typeof(EsportsRegion));
            for (int i = 0; i < needed; i++)
            {
                PlayerRole role = CoreFiveRoles[rng.NextInt(CoreFiveRoles.Length)];
                EsportsRegion region = regions[rng.NextInt(regions.Length)];
                float skill = rng.Range(48f, 66f);
                Player p = PlayerFactory.CreateProceduralPlayer(
                    $"ply_fa_{Guid.NewGuid().ToString("N").Substring(0, 8)}",
                    region,
                    skill,
                    PlayerFactory.ClampStat(skill + rng.Range(10f, 26f)),
                    currentDate,
                    state.ActiveRuleset,
                    rng,
                    role,
                    rng.Range(16, 21));
                state.Players.Add(p);
            }
        }

        private static void GraduateAiAcademyProspects(WorldState state, GameDate currentDate, IRandom rng)
        {
            // Periodically graduate 4 high-potential youth academy prospects into the global market
            var regions = (EsportsRegion[])Enum.GetValues(typeof(EsportsRegion));
            for (int i = 0; i < 4; i++)
            {
                PlayerRole role = CoreFiveRoles[rng.NextInt(CoreFiveRoles.Length)];
                EsportsRegion region = regions[rng.NextInt(regions.Length)];
                float skill = rng.Range(54f, 68f);
                float potential = PlayerFactory.ClampStat(skill + rng.Range(18f, 34f));
                Player graduate = PlayerFactory.CreateProceduralPlayer(
                    $"ply_grad_{currentDate.Year}_{Guid.NewGuid().ToString("N").Substring(0, 7)}",
                    region,
                    skill,
                    potential,
                    currentDate,
                    state.ActiveRuleset,
                    rng,
                    role,
                    rng.Range(16, 19));
                state.Players.Add(graduate);
            }
        }

        private static PlayerRole PickMissingRole(Team team)
        {
            for (int i = 0; i < CoreFiveRoles.Length; i++)
            {
                PlayerRole candidate = CoreFiveRoles[i];
                if (!team.StarterSlots.Exists(s => s.AssignedRole == candidate))
                {
                    return candidate;
                }
            }
            return PlayerRole.Rifler;
        }

        private static Player FindBestFreeAgentForRole(
            List<Player> freeAgents,
            PlayerRole role,
            EsportsRegion orgRegion,
            AiOrganizationProfile profile)
        {
            Player best = null;
            float bestScore = float.MinValue;

            for (int i = 0; i < freeAgents.Count; i++)
            {
                Player p = freeAgents[i];
                float score = PlayerRatingCalculator.CalculateRoleRating(p.Gameplay, p.Mental, p.Roles, role);
                if (profile != null && profile.PreferRegionalTalent && p.Region == orgRegion)
                {
                    score += 5f;
                }
                if (profile != null && profile.TransferPolicy == AiTransferPolicy.DevelopYouth)
                {
                    score += Math.Max(0f, p.Potential - score) * 0.35f;
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    best = p;
                }
            }

            return best;
        }
    }
}
