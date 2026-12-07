using System;
using System.Collections.Generic;
using CSManager.Core.Persistence;
using CSManager.Core.Random;
using CSManager.Core.Time;
using CSManager.Domain.World;
using CSManager.Simulation.Players;

namespace CSManager.Simulation.Persistence
{
    /// <summary>
    /// Migrates Stage 1 (SchemaVersion = 1) WorldState saves to Stage 2 (SchemaVersion = 2)
    /// by seeding rosters and players if the Players list was absent.
    /// </summary>
    public sealed class WorldStateV1ToV2Migration : ISaveMigration
    {
        private readonly ISaveSerializer _serializer;

        public int FromVersion => 1;
        public int ToVersion => 2;

        public WorldStateV1ToV2Migration(ISaveSerializer serializer)
        {
            _serializer = serializer ?? throw new ArgumentNullException(nameof(serializer));
        }

        public string MigratePayload(string payloadJson)
        {
            WorldState state = _serializer.Deserialize<WorldState>(payloadJson);
            state.SchemaVersion = 2;

            if (state.SpawnedHistoricalPlayerIds == null)
            {
                state.SpawnedHistoricalPlayerIds = new List<string>();
            }

            if (state.Players == null)
            {
                state.Players = new List<Domain.Players.Player>();
            }

            if (state.Players.Count == 0 && state.Teams != null && state.Teams.Count > 0)
            {
                GameDate date = GameDate.Parse(state.CurrentDateIso);
                var rng = SeededRandom.FromState(state.RngState != 0 ? state.RngState : (state.Seed != 0 ? state.Seed : 1UL));
                PlayerWorldSeeder.PopulateInitialWorldPlayers(state, date, rng);
                state.RngState = rng.State;
            }

            return _serializer.Serialize(state);
        }
    }

    /// <summary>
    /// Migrates Stage 2 (SchemaVersion = 2) WorldState saves to Stage 3 (SchemaVersion = 3).
    /// </summary>
    public sealed class WorldStateV2ToV3Migration : ISaveMigration
    {
        private readonly ISaveSerializer _serializer;

        public int FromVersion => 2;
        public int ToVersion => 3;

        public WorldStateV2ToV3Migration(ISaveSerializer serializer)
        {
            _serializer = serializer ?? throw new ArgumentNullException(nameof(serializer));
        }

        public string MigratePayload(string payloadJson)
        {
            WorldState state = _serializer.Deserialize<WorldState>(payloadJson);
            state.SchemaVersion = 3;
            if (state.RecentMatches == null)
            {
                state.RecentMatches = new List<Domain.MatchEngine.MatchSummaryRecord>();
            }
            return _serializer.Serialize(state);
        }
    }

    /// <summary>
    /// Migrates Stage 3 (SchemaVersion = 3) WorldState saves to Stage 4 (SchemaVersion = 4).
    /// </summary>
    public sealed class WorldStateV3ToV4Migration : ISaveMigration
    {
        private readonly ISaveSerializer _serializer;

        public int FromVersion => 3;
        public int ToVersion => 4;

        public WorldStateV3ToV4Migration(ISaveSerializer serializer)
        {
            _serializer = serializer ?? throw new ArgumentNullException(nameof(serializer));
        }

        public string MigratePayload(string payloadJson)
        {
            WorldState state = _serializer.Deserialize<WorldState>(payloadJson);
            state.SchemaVersion = 4;

            if (state.StaffMembers == null) state.StaffMembers = new List<Domain.Staff.StaffMember>();
            if (state.ActiveLoans == null) state.ActiveLoans = new List<Domain.Transfers.ActiveLoanRecord>();
            if (state.TransferRumors == null) state.TransferRumors = new List<Domain.Transfers.TransferRumor>();

            if (state.Organizations != null)
            {
                for (int i = 0; i < state.Organizations.Count; i++)
                {
                    var org = state.Organizations[i];
                    if (org.StaffIds == null) org.StaffIds = new List<string>();
                    if (org.ScoutReports == null) org.ScoutReports = new List<Domain.Transfers.ScoutedPlayerReport>();
                    if (org.Bootcamp == null) org.Bootcamp = new Domain.Training.BootcampState();
                }
            }

            if (state.Teams != null)
            {
                for (int i = 0; i < state.Teams.Count; i++)
                {
                    var team = state.Teams[i];
                    if (team.TrainingSchedule == null) team.TrainingSchedule = Domain.Training.WeeklyTrainingSchedule.CreateDefault();
                    if (team.Tactics == null) team.Tactics = new Domain.Tactics.TeamTacticsProfile();
                }
            }

            return _serializer.Serialize(state);
        }
    }

    /// <summary>
    /// Migrates Stage 4 (SchemaVersion = 4) WorldState saves to Stage 5 (SchemaVersion = 5).
    /// </summary>
    public sealed class WorldStateV4ToV5Migration : ISaveMigration
    {
        private readonly ISaveSerializer _serializer;

        public int FromVersion => 4;
        public int ToVersion => 5;

        public WorldStateV4ToV5Migration(ISaveSerializer serializer)
        {
            _serializer = serializer ?? throw new ArgumentNullException(nameof(serializer));
        }

        public string MigratePayload(string payloadJson)
        {
            WorldState state = _serializer.Deserialize<WorldState>(payloadJson);
            state.SchemaVersion = 5;
            var rng = SeededRandom.FromState(state.RngState != 0 ? state.RngState : (state.Seed != 0 ? state.Seed : 1UL));
            Simulation.AI.AiWorldCoordinator.EnsureAllAiProfiles(state, rng);
            state.RngState = rng.State;
            return _serializer.Serialize(state);
        }
    }

    /// <summary>
    /// Migrates Stage 5 (SchemaVersion = 5) WorldState saves to Stage 6 (SchemaVersion = 6).
    /// </summary>
    public sealed class WorldStateV5ToV6Migration : ISaveMigration
    {
        private readonly ISaveSerializer _serializer;

        public int FromVersion => 5;
        public int ToVersion => 6;

        public WorldStateV5ToV6Migration(ISaveSerializer serializer)
        {
            _serializer = serializer ?? throw new ArgumentNullException(nameof(serializer));
        }

        public string MigratePayload(string payloadJson)
        {
            WorldState state = _serializer.Deserialize<WorldState>(payloadJson);
            state.SchemaVersion = 6;
            if (state.ActiveTournaments == null) state.ActiveTournaments = new List<Domain.Competitions.Tournament>();
            if (state.CompletedTournaments == null) state.CompletedTournaments = new List<Domain.Competitions.TournamentHistoryRecord>();
            if (state.PendingInvites == null) state.PendingInvites = new List<Domain.Competitions.TournamentInvite>();
            if (state.Organizations != null)
            {
                for (int i = 0; i < state.Organizations.Count; i++)
                {
                    if (state.Organizations[i].Achievements == null) state.Organizations[i].Achievements = new List<string>();
                }
            }
            return _serializer.Serialize(state);
        }
    }

    /// <summary>
    /// Migrates Stage 6 (SchemaVersion = 6) WorldState saves to Stage 7 (SchemaVersion = 7).
    /// </summary>
    public sealed class WorldStateV6ToV7Migration : ISaveMigration
    {
        private readonly ISaveSerializer _serializer;

        public int FromVersion => 6;
        public int ToVersion => 7;

        public WorldStateV6ToV7Migration(ISaveSerializer serializer)
        {
            _serializer = serializer ?? throw new ArgumentNullException(nameof(serializer));
        }

        public string MigratePayload(string payloadJson)
        {
            WorldState state = _serializer.Deserialize<WorldState>(payloadJson);
            state.SchemaVersion = 7;
            if (state.SocialFeed == null) state.SocialFeed = new List<Domain.Media.SocialPost>();

            if (state.Organizations != null)
            {
                for (int i = 0; i < state.Organizations.Count; i++)
                {
                    var org = state.Organizations[i];
                    if (org.Infrastructure == null) org.Infrastructure = new Domain.Finance.OrganizationInfrastructure();
                    if (org.Sponsors == null) org.Sponsors = new List<Domain.Finance.SponsorDeal>();
                    if (org.SponsorOffers == null) org.SponsorOffers = new List<Domain.Finance.SponsorOffer>();
                    if (org.Loans == null) org.Loans = new List<Domain.Finance.DebtLoan>();
                    if (org.FinancialReports == null) org.FinancialReports = new List<Domain.Finance.MonthlyFinancialReport>();
                    if (org.Media == null) org.Media = new Domain.Media.MediaProfile();
                }
            }
            return _serializer.Serialize(state);
        }
    }

    /// <summary>
    /// Migrates Stage 7 (SchemaVersion = 7) WorldState saves to Stage 8 (SchemaVersion = 8)
    /// adding HLTV/VRS ranking event/match logs and team 3-man core tracking.
    /// </summary>
    public sealed class WorldStateV7ToV8Migration : ISaveMigration
    {
        private readonly ISaveSerializer _serializer;

        public int FromVersion => 7;
        public int ToVersion => 8;

        public WorldStateV7ToV8Migration(ISaveSerializer serializer)
        {
            _serializer = serializer ?? throw new ArgumentNullException(nameof(serializer));
        }

        public string MigratePayload(string payloadJson)
        {
            WorldState state = _serializer.Deserialize<WorldState>(payloadJson);
            state.SchemaVersion = 8;
            if (state.RankingMatchLog == null) state.RankingMatchLog = new List<Domain.Competitions.RankingMatchEntry>();
            if (state.RankingEventLog == null) state.RankingEventLog = new List<Domain.Competitions.RankingEventResultEntry>();

            if (state.Teams != null)
            {
                for (int i = 0; i < state.Teams.Count; i++)
                {
                    var t = state.Teams[i];
                    if (t.LastRankCorePlayerIds == null) t.LastRankCorePlayerIds = new List<string>();
                    if (t.HltvRosterRetention <= 0f) t.HltvRosterRetention = 1.0f;
                }
            }

            return _serializer.Serialize(state);
        }
    }

    /// <summary>
    /// Migrates Stage 8 (SchemaVersion = 8) WorldState saves to Stage 9 (SchemaVersion = 9)
    /// initializing HLTV player career statistics, trophies/awards, and recent matches.
    /// </summary>
    public sealed class WorldStateV8ToV9Migration : ISaveMigration
    {
        private readonly ISaveSerializer _serializer;

        public int FromVersion => 8;
        public int ToVersion => 9;

        public WorldStateV8ToV9Migration(ISaveSerializer serializer)
        {
            _serializer = serializer ?? throw new ArgumentNullException(nameof(serializer));
        }

        public string MigratePayload(string payloadJson)
        {
            WorldState state = _serializer.Deserialize<WorldState>(payloadJson);
            state.SchemaVersion = 9;
            if (state.Players != null)
            {
                for (int i = 0; i < state.Players.Count; i++)
                {
                    var p = state.Players[i];
                    if (p.CareerStats == null) p.CareerStats = new Domain.Players.PlayerCareerStats();
                    if (p.Awards == null) p.Awards = new List<Domain.Players.PlayerAwardEntry>();
                    if (p.RecentMatches == null) p.RecentMatches = new List<Domain.Players.PlayerRecentMatchEntry>();
                }
            }
            return _serializer.Serialize(state);
        }
    }
}
