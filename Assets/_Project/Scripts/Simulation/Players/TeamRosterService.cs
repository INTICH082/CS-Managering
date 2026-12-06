using System;
using System.Collections.Generic;
using CSManager.Domain.Organization;
using CSManager.Domain.Players;
using CSManager.Domain.World;

namespace CSManager.Simulation.Players
{
    public sealed class TeamEvaluationSummary
    {
        public float AverageStarterRating { get; set; }
        public float EffectiveRating { get; set; }
        public bool HasIgl { get; set; }
        public bool HasAwper { get; set; }
        public int StarterCount { get; set; }
    }

    /// <summary>
    /// Helper service for querying team rosters, assigning starter roles, and evaluating lineup balance.
    /// </summary>
    public static class TeamRosterService
    {
        public static List<Player> GetTeamPlayers(WorldState state, string teamId)
        {
            var result = new List<Player>();
            if (state?.Players == null || string.IsNullOrEmpty(teamId)) return result;

            for (int i = 0; i < state.Players.Count; i++)
            {
                if (string.Equals(state.Players[i].TeamId, teamId, StringComparison.Ordinal))
                {
                    result.Add(state.Players[i]);
                }
            }
            return result;
        }

        public static List<Player> GetFreeAgents(WorldState state, int maxCount = 200)
        {
            var result = new List<Player>();
            if (state?.Players == null) return result;

            for (int i = 0; i < state.Players.Count; i++)
            {
                if (state.Players[i].Status == RosterStatus.FreeAgent)
                {
                    result.Add(state.Players[i]);
                }
            }

            result.Sort((a, b) => b.OverallRating.CompareTo(a.OverallRating));
            if (result.Count > maxCount)
            {
                result.RemoveRange(maxCount, result.Count - maxCount);
            }
            return result;
        }

        public static bool SetStarterRole(WorldState state, string teamId, string playerId, PlayerRole newRole)
        {
            Team team = state?.Teams?.Find(t => string.Equals(t.Id, teamId, StringComparison.Ordinal));
            if (team == null) return false;

            TeamRoleSlot slot = team.StarterSlots.Find(s => string.Equals(s.PlayerId, playerId, StringComparison.Ordinal));
            if (slot == null) return false;

            slot.AssignedRole = newRole;
            return true;
        }

        public static bool PromoteSubToStarter(WorldState state, string teamId, string subPlayerId, string starterToBenchId)
        {
            Team team = state?.Teams?.Find(t => string.Equals(t.Id, teamId, StringComparison.Ordinal));
            Player sub = state?.Players?.Find(p => string.Equals(p.Id, subPlayerId, StringComparison.Ordinal));
            if (team == null || sub == null || !string.Equals(sub.TeamId, teamId, StringComparison.Ordinal))
            {
                return false;
            }

            if (team.StarterSlots.Count < 5 && !team.StarterSlots.Exists(s => s.PlayerId == sub.Id))
            {
                sub.Status = RosterStatus.Starter;
                team.StarterSlots.Add(new TeamRoleSlot { PlayerId = sub.Id, AssignedRole = sub.PrimaryRole });
                return true;
            }

            TeamRoleSlot oldSlot = team.StarterSlots.Find(s => string.Equals(s.PlayerId, starterToBenchId, StringComparison.Ordinal));
            Player oldStarter = state.Players.Find(p => string.Equals(p.Id, starterToBenchId, StringComparison.Ordinal));
            if (oldSlot == null || oldStarter == null) return false;

            oldStarter.Status = RosterStatus.Substitute;
            sub.Status = RosterStatus.Starter;
            oldSlot.PlayerId = sub.Id;
            return true;
        }

        public static TeamEvaluationSummary EvaluateTeam(WorldState state, Team team)
        {
            var summary = new TeamEvaluationSummary();
            if (state == null || team == null || team.StarterSlots.Count == 0)
            {
                return summary;
            }

            float totalRoleRating = 0f;
            int counted = 0;

            for (int i = 0; i < team.StarterSlots.Count; i++)
            {
                TeamRoleSlot slot = team.StarterSlots[i];
                Player p = state.Players.Find(x => string.Equals(x.Id, slot.PlayerId, StringComparison.Ordinal));
                if (p == null) continue;

                float roleRating = PlayerRatingCalculator.CalculateRoleRating(p.Gameplay, p.Mental, p.Roles, slot.AssignedRole);
                totalRoleRating += roleRating;
                counted++;

                if (slot.AssignedRole == PlayerRole.IGL) summary.HasIgl = true;
                if (slot.AssignedRole == PlayerRole.AWPer) summary.HasAwper = true;
            }

            summary.StarterCount = counted;
            if (counted == 0) return summary;

            summary.AverageStarterRating = totalRoleRating / counted;
            float penalty = 0f;
            if (counted < 5) penalty += (5 - counted) * 12f;
            if (!summary.HasIgl) penalty += 5.5f;
            if (!summary.HasAwper) penalty += 3.0f;

            float synergyBonus = (team.TeamSynergy - 50f) * 0.08f;
            summary.EffectiveRating = Math.Max(1f, Math.Min(99f, summary.AverageStarterRating - penalty + synergyBonus));
            return summary;
        }
    }
}
