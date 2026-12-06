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
}
