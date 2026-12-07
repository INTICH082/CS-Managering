using System;
using System.Collections.Generic;
using CSManager.Core.Time;
using CSManager.Domain.Competitions;
using CSManager.Domain.MatchEngine;
using CSManager.Domain.Organization;

namespace CSManager.Simulation.Competitions
{
    /// <summary>
    /// Generates and advances fixtures for Single Elimination, Double Elimination,
    /// Round Robin, Swiss System, and Groups + Playoffs formats.
    /// </summary>
    public static class BracketGenerator
    {
        public static void InitializeTournamentStage(Tournament tournament, List<Team> seededTeams, GameDate startDate)
        {
            tournament.ParticipatingTeamIds.Clear();
            tournament.Standings.Clear();
            tournament.Fixtures.Clear();
            tournament.CurrentRound = 1;
            tournament.IsPlayoffsStarted = false;

            for (int i = 0; i < seededTeams.Count; i++)
            {
                Team t = seededTeams[i];
                tournament.ParticipatingTeamIds.Add(t.Id);
                tournament.Standings.Add(new TournamentStandingRow
                {
                    TeamId = t.Id,
                    TeamName = t.Name,
                    TeamTag = t.Tag,
                    GroupIndex = tournament.Format == TournamentFormat.GroupsAndPlayoffs ? (i % 2) : 0
                });
            }

            switch (tournament.Format)
            {
                case TournamentFormat.SingleElimination:
                    BuildEliminationRound(tournament, seededTeams, TournamentStageKind.Playoffs, 1, startDate, SeriesFormat.Bo3);
                    break;

                case TournamentFormat.DoubleElimination:
                    BuildEliminationRound(tournament, seededTeams, TournamentStageKind.UpperBracket, 1, startDate, SeriesFormat.Bo3);
                    break;

                case TournamentFormat.RoundRobin:
                    BuildRoundRobinGroup(tournament, seededTeams, 0, startDate, SeriesFormat.Bo1);
                    break;

                case TournamentFormat.SwissSystem:
                    BuildNextSwissRound(tournament, startDate);
                    break;

                case TournamentFormat.GroupsAndPlayoffs:
                    var g0 = new List<Team>();
                    var g1 = new List<Team>();
                    for (int i = 0; i < seededTeams.Count; i++)
                    {
                        if (i % 2 == 0) g0.Add(seededTeams[i]);
                        else g1.Add(seededTeams[i]);
                    }
                    BuildRoundRobinGroup(tournament, g0, 0, startDate, SeriesFormat.Bo1);
                    BuildRoundRobinGroup(tournament, g1, 1, startDate, SeriesFormat.Bo1);
                    break;
            }
        }

        public static bool TryAdvanceTournament(Tournament tournament, List<Team> allTeams, GameDate currentDate)
        {
            // Check if there are still uncompleted fixtures in current active phase
            for (int i = 0; i < tournament.Fixtures.Count; i++)
            {
                if (!tournament.Fixtures[i].IsCompleted) return false;
            }

            switch (tournament.Format)
            {
                case TournamentFormat.SingleElimination:
                    return AdvanceSingleElimination(tournament, allTeams, TournamentStageKind.Playoffs, currentDate);

                case TournamentFormat.DoubleElimination:
                    return AdvanceDoubleElimination(tournament, allTeams, currentDate);

                case TournamentFormat.RoundRobin:
                    FinalizeLeagueStandings(tournament);
                    return true;

                case TournamentFormat.SwissSystem:
                    return AdvanceSwissOrPlayoffs(tournament, allTeams, currentDate);

                case TournamentFormat.GroupsAndPlayoffs:
                    return AdvanceGroupsOrPlayoffs(tournament, allTeams, currentDate);

                default:
                    return true;
            }
        }

        private static bool AdvanceSingleElimination(Tournament tournament, List<Team> allTeams, TournamentStageKind stage, GameDate currentDate)
        {
            List<TournamentFixture> lastRound = FindFixturesForStageRound(tournament, stage, tournament.CurrentRound);
            if (lastRound.Count == 1)
            {
                tournament.ChampionTeamId = lastRound[0].WinnerTeamId;
                tournament.RunnerUpTeamId = lastRound[0].LoserTeamId;
                return true;
            }

            var winners = new List<Team>();
            for (int i = 0; i < lastRound.Count; i++)
            {
                Team w = allTeams.Find(t => t.Id == lastRound[i].WinnerTeamId);
                if (w != null) winners.Add(w);
            }

            tournament.CurrentRound++;
            SeriesFormat fmt = winners.Count == 2 && tournament.Tier >= TournamentTier.LanEvent ? SeriesFormat.Bo5 : SeriesFormat.Bo3;
            BuildEliminationRound(tournament, winners, stage, tournament.CurrentRound, currentDate.AddDays(1), fmt);
            return false;
        }

        private static bool AdvanceDoubleElimination(Tournament tournament, List<Team> allTeams, GameDate currentDate)
        {
            List<TournamentFixture> gf = tournament.Fixtures.FindAll(f => f.Stage == TournamentStageKind.GrandFinal);
            if (gf.Count > 0)
            {
                tournament.ChampionTeamId = gf[0].WinnerTeamId;
                tournament.RunnerUpTeamId = gf[0].LoserTeamId;
                return true;
            }

            // Collect current winners of Upper Bracket & Lower Bracket
            List<TournamentFixture> upperRound = FindLatestStageFixtures(tournament, TournamentStageKind.UpperBracket);
            List<TournamentFixture> lowerRound = FindLatestStageFixtures(tournament, TournamentStageKind.LowerBracket);

            if (upperRound.Count == 1 && lowerRound.Count == 1 && tournament.CurrentRound >= 2)
            {
                // Schedule Grand Final (Upper Champion vs Lower Champion)
                Team upperChamp = allTeams.Find(t => t.Id == upperRound[0].WinnerTeamId);
                Team lowerChamp = allTeams.Find(t => t.Id == lowerRound[0].WinnerTeamId);
                if (upperChamp != null && lowerChamp != null)
                {
                    tournament.CurrentRound++;
                    SeriesFormat gfFmt = tournament.Tier >= TournamentTier.LanEvent ? SeriesFormat.Bo5 : SeriesFormat.Bo3;
                    tournament.Fixtures.Add(CreateFixture(tournament, TournamentStageKind.GrandFinal, tournament.CurrentRound, 0, currentDate.AddDays(1), gfFmt, upperChamp.Id, lowerChamp.Id, "Grand Final"));
                    return false;
                }
            }

            tournament.CurrentRound++;
            GameDate nextDate = currentDate.AddDays(1);

            // Upper Bracket next round
            var upperLosers = new List<Team>();
            var upperWinners = new List<Team>();
            for (int i = 0; i < upperRound.Count; i++)
            {
                Team w = allTeams.Find(t => t.Id == upperRound[i].WinnerTeamId);
                Team l = allTeams.Find(t => t.Id == upperRound[i].LoserTeamId);
                if (w != null) upperWinners.Add(w);
                if (l != null) upperLosers.Add(l);
            }

            if (upperWinners.Count >= 2)
            {
                BuildEliminationRound(tournament, upperWinners, TournamentStageKind.UpperBracket, tournament.CurrentRound, nextDate, SeriesFormat.Bo3);
            }

            // Lower Bracket formation/advancement
            var lowerNextPool = new List<Team>();
            for (int i = 0; i < lowerRound.Count; i++)
            {
                Team lw = allTeams.Find(t => t.Id == lowerRound[i].WinnerTeamId);
                if (lw != null) lowerNextPool.Add(lw);
            }
            lowerNextPool.AddRange(upperLosers);

            if (lowerNextPool.Count >= 2)
            {
                BuildEliminationRound(tournament, lowerNextPool, TournamentStageKind.LowerBracket, tournament.CurrentRound, nextDate, SeriesFormat.Bo3);
            }
            else if (upperWinners.Count == 1 && lowerNextPool.Count == 1)
            {
                tournament.Fixtures.Add(CreateFixture(tournament, TournamentStageKind.GrandFinal, tournament.CurrentRound, 0, nextDate, SeriesFormat.Bo3, upperWinners[0].Id, lowerNextPool[0].Id, "Grand Final"));
            }

            return false;
        }

        private static bool AdvanceSwissOrPlayoffs(Tournament tournament, List<Team> allTeams, GameDate currentDate)
        {
            if (tournament.IsPlayoffsStarted)
            {
                return AdvanceSingleElimination(tournament, allTeams, TournamentStageKind.Playoffs, currentDate);
            }

            // Mark 3 wins qualified / 3 losses eliminated
            int qualifiedCount = 0;
            int activeCount = 0;
            for (int i = 0; i < tournament.Standings.Count; i++)
            {
                TournamentStandingRow row = tournament.Standings[i];
                if (row.Wins >= 3)
                {
                    row.IsQualified = true;
                    qualifiedCount++;
                }
                else if (row.Losses >= 3)
                {
                    row.IsEliminated = true;
                }
                else
                {
                    activeCount++;
                }
            }

            if (activeCount >= 2)
            {
                tournament.CurrentRound++;
                BuildNextSwissRound(tournament, currentDate.AddDays(1));
                return false;
            }

            // Transition to Single-Elimination Playoffs with qualified teams
            var playoffTeams = new List<Team>();
            SortStandings(tournament.Standings);
            for (int i = 0; i < tournament.Standings.Count && playoffTeams.Count < 8; i++)
            {
                if (tournament.Standings[i].IsQualified || (!tournament.Standings[i].IsEliminated && playoffTeams.Count < 8))
                {
                    Team t = allTeams.Find(x => x.Id == tournament.Standings[i].TeamId);
                    if (t != null) playoffTeams.Add(t);
                }
            }

            if (playoffTeams.Count < 2)
            {
                FinalizeLeagueStandings(tournament);
                return true;
            }

            tournament.IsPlayoffsStarted = true;
            tournament.CurrentRound = 1;
            BuildEliminationRound(tournament, playoffTeams, TournamentStageKind.Playoffs, 1, currentDate.AddDays(1), SeriesFormat.Bo3);
            return false;
        }

        private static bool AdvanceGroupsOrPlayoffs(Tournament tournament, List<Team> allTeams, GameDate currentDate)
        {
            if (tournament.IsPlayoffsStarted)
            {
                return AdvanceSingleElimination(tournament, allTeams, TournamentStageKind.Playoffs, currentDate);
            }

            // Pick top 2 from each group into 4-team Playoffs
            var group0 = tournament.Standings.FindAll(s => s.GroupIndex == 0);
            var group1 = tournament.Standings.FindAll(s => s.GroupIndex == 1);
            SortStandings(group0);
            SortStandings(group1);

            var playoffTeams = new List<Team>();
            AddTopN(group0, allTeams, playoffTeams, 2);
            AddTopN(group1, allTeams, playoffTeams, 2);

            if (playoffTeams.Count < 2)
            {
                FinalizeLeagueStandings(tournament);
                return true;
            }

            // Cross-seed: A1 vs B2, B1 vs A2
            if (playoffTeams.Count == 4)
            {
                Team a1 = playoffTeams[0];
                Team a2 = playoffTeams[1];
                Team b1 = playoffTeams[2];
                Team b2 = playoffTeams[3];
                playoffTeams = new List<Team> { a1, b2, b1, a2 };
            }

            tournament.IsPlayoffsStarted = true;
            tournament.CurrentRound = 1;
            BuildEliminationRound(tournament, playoffTeams, TournamentStageKind.Playoffs, 1, currentDate.AddDays(1), SeriesFormat.Bo3);
            return false;
        }

        private static void BuildNextSwissRound(Tournament tournament, GameDate date)
        {
            var active = tournament.Standings.FindAll(s => !s.IsQualified && !s.IsEliminated);
            active.Sort((a, b) =>
            {
                int cmp = b.Wins.CompareTo(a.Wins);
                if (cmp != 0) return cmp;
                cmp = a.Losses.CompareTo(b.Losses);
                return cmp != 0 ? cmp : b.RoundDiff.CompareTo(a.RoundDiff);
            });

            var used = new HashSet<string>(StringComparer.Ordinal);
            int slot = 0;
            for (int i = 0; i < active.Count; i++)
            {
                TournamentStandingRow a = active[i];
                if (used.Contains(a.TeamId)) continue;

                // Pick opponent with closest record who hasn't played A yet if possible
                TournamentStandingRow opponent = null;
                for (int j = i + 1; j < active.Count; j++)
                {
                    TournamentStandingRow cand = active[j];
                    if (used.Contains(cand.TeamId)) continue;
                    if (!HavePlayed(tournament, a.TeamId, cand.TeamId))
                    {
                        opponent = cand;
                        break;
                    }
                }

                if (opponent == null)
                {
                    for (int j = i + 1; j < active.Count; j++)
                    {
                        if (!used.Contains(active[j].TeamId))
                        {
                            opponent = active[j];
                            break;
                        }
                    }
                }

                if (opponent == null) break;

                used.Add(a.TeamId);
                used.Add(opponent.TeamId);
                bool eliminationOrAdvancement = a.Wins == 2 || a.Losses == 2 || opponent.Wins == 2 || opponent.Losses == 2;
                SeriesFormat fmt = eliminationOrAdvancement ? SeriesFormat.Bo3 : SeriesFormat.Bo1;
                tournament.Fixtures.Add(CreateFixture(
                    tournament,
                    TournamentStageKind.SwissStage,
                    tournament.CurrentRound,
                    slot++,
                    date,
                    fmt,
                    a.TeamId,
                    opponent.TeamId,
                    $"Swiss R{tournament.CurrentRound} ({a.Wins}-{a.Losses})"));
            }
        }

        private static void BuildRoundRobinGroup(Tournament tournament, List<Team> teams, int groupIndex, GameDate startDate, SeriesFormat format)
        {
            if (teams == null || teams.Count < 2) return;

            var ring = new List<Team>(teams);
            if (ring.Count % 2 == 1)
            {
                ring.Add(null); // Bye slot
            }

            int n = ring.Count;
            int totalRounds = n - 1;
            int half = n / 2;
            char groupChar = (char)('A' + groupIndex);

            for (int r = 0; r < totalRounds; r++)
            {
                GameDate matchDate = startDate.AddDays(r);
                int slot = 0;
                for (int i = 0; i < half; i++)
                {
                    Team a = ring[i];
                    Team b = ring[n - 1 - i];
                    if (a != null && b != null)
                    {
                        tournament.Fixtures.Add(CreateFixture(
                            tournament,
                            TournamentStageKind.GroupStage,
                            r + 1,
                            slot++,
                            matchDate,
                            format,
                            a.Id,
                            b.Id,
                            $"Group {groupChar} R{r + 1}"));
                    }
                }

                // Rotate clockwise keeping ring[0] fixed
                Team last = ring[n - 1];
                for (int k = n - 1; k > 1; k--)
                {
                    ring[k] = ring[k - 1];
                }
                ring[1] = last;
            }
        }

        private static void BuildEliminationRound(
            Tournament tournament,
            List<Team> teams,
            TournamentStageKind stage,
            int roundIndex,
            GameDate date,
            SeriesFormat format)
        {
            int slot = 0;
            string roundLabel = teams.Count == 2
                ? "Final"
                : (teams.Count == 4 ? "Semifinal" : (teams.Count == 8 ? "Quarterfinal" : $"Round of {teams.Count}"));
            for (int i = 0; i + 1 < teams.Count; i += 2)
            {
                tournament.Fixtures.Add(CreateFixture(
                    tournament,
                    stage,
                    roundIndex,
                    slot++,
                    date,
                    format,
                    teams[i].Id,
                    teams[i + 1].Id,
                    $"{stage} {roundLabel}"));
            }
        }

        private static TournamentFixture CreateFixture(
            Tournament tournament,
            TournamentStageKind stage,
            int roundIndex,
            int slot,
            GameDate date,
            SeriesFormat format,
            string teamAId,
            string teamBId,
            string label)
        {
            return new TournamentFixture
            {
                Id = $"fix_{tournament.Id}_{stage}_{roundIndex}_{slot}_{Guid.NewGuid().ToString("N").Substring(0, 5)}",
                TournamentId = tournament.Id,
                Stage = stage,
                RoundIndex = roundIndex,
                BracketSlot = slot,
                ScheduledDateIso = date.ToIsoString(),
                Format = format,
                TeamAId = teamAId,
                TeamBId = teamBId,
                Label = label
            };
        }

        private static List<TournamentFixture> FindFixturesForStageRound(Tournament tournament, TournamentStageKind stage, int roundIndex)
        {
            return tournament.Fixtures.FindAll(f => f.Stage == stage && f.RoundIndex == roundIndex);
        }

        private static List<TournamentFixture> FindLatestStageFixtures(Tournament tournament, TournamentStageKind stage)
        {
            int maxRound = 0;
            for (int i = 0; i < tournament.Fixtures.Count; i++)
            {
                if (tournament.Fixtures[i].Stage == stage && tournament.Fixtures[i].RoundIndex > maxRound)
                {
                    maxRound = tournament.Fixtures[i].RoundIndex;
                }
            }
            return maxRound == 0 ? new List<TournamentFixture>() : FindFixturesForStageRound(tournament, stage, maxRound);
        }

        private static bool HavePlayed(Tournament tournament, string aId, string bId)
        {
            for (int i = 0; i < tournament.Fixtures.Count; i++)
            {
                TournamentFixture f = tournament.Fixtures[i];
                if ((f.TeamAId == aId && f.TeamBId == bId) || (f.TeamAId == bId && f.TeamBId == aId))
                {
                    return true;
                }
            }
            return false;
        }

        private static void FinalizeLeagueStandings(Tournament tournament)
        {
            SortStandings(tournament.Standings);
            if (tournament.Standings.Count >= 1) tournament.ChampionTeamId = tournament.Standings[0].TeamId;
            if (tournament.Standings.Count >= 2) tournament.RunnerUpTeamId = tournament.Standings[1].TeamId;
        }

        public static void SortStandings(List<TournamentStandingRow> rows)
        {
            rows.Sort((a, b) =>
            {
                int cmp = b.Wins.CompareTo(a.Wins);
                if (cmp != 0) return cmp;
                cmp = b.MapDiff.CompareTo(a.MapDiff);
                return cmp != 0 ? cmp : b.RoundDiff.CompareTo(a.RoundDiff);
            });
        }

        private static void AddTopN(List<TournamentStandingRow> rows, List<Team> allTeams, List<Team> output, int n)
        {
            for (int i = 0; i < rows.Count && i < n; i++)
            {
                Team t = allTeams.Find(x => x.Id == rows[i].TeamId);
                if (t != null) output.Add(t);
            }
        }
    }
}
