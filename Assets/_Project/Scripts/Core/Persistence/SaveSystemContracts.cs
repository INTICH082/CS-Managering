using System;
using System.Collections.Generic;
using CSManager.Core.Time;

namespace CSManager.Core.Persistence
{
    public sealed class SaveEnvelope
    {
        public int SchemaVersion { get; set; }
        public string SaveId { get; set; }
        public string CampaignName { get; set; }
        public string GameDateIso { get; set; }
        public string SavedAtUtcIso { get; set; }
        public bool IsAutoSave { get; set; }
        public string PayloadJson { get; set; }
    }

    public interface ISaveMigration
    {
        int FromVersion { get; }
        int ToVersion { get; }
        string MigratePayload(string payloadJson);
    }

    public interface ISaveSerializer
    {
        string Serialize<T>(T value);
        T Deserialize<T>(string json);
    }

    /// <summary>
    /// Upgrades legacy save payloads sequentially to CurrentSchemaVersion before deserializing WorldState.
    /// </summary>
    public sealed class SaveMigrationPipeline
    {
        private readonly Dictionary<int, ISaveMigration> _migrationsBySourceVersion = new Dictionary<int, ISaveMigration>();

        public int CurrentSchemaVersion { get; }

        public SaveMigrationPipeline(int currentSchemaVersion, IEnumerable<ISaveMigration> migrations = null)
        {
            if (currentSchemaVersion < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(currentSchemaVersion));
            }

            CurrentSchemaVersion = currentSchemaVersion;

            if (migrations != null)
            {
                foreach (ISaveMigration migration in migrations)
                {
                    if (migration == null) continue;
                    if (migration.ToVersion <= migration.FromVersion)
                    {
                        throw new ArgumentException("Migration ToVersion must be greater than FromVersion.");
                    }

                    _migrationsBySourceVersion[migration.FromVersion] = migration;
                }
            }
        }

        public SaveEnvelope MigrateToCurrent(SaveEnvelope envelope)
        {
            if (envelope == null)
            {
                throw new ArgumentNullException(nameof(envelope));
            }

            if (envelope.SchemaVersion > CurrentSchemaVersion)
            {
                throw new InvalidOperationException(
                    $"Save schema version {envelope.SchemaVersion} is newer than supported version {CurrentSchemaVersion}.");
            }

            int version = envelope.SchemaVersion;
            string payload = envelope.PayloadJson ?? string.Empty;

            while (version < CurrentSchemaVersion)
            {
                if (!_migrationsBySourceVersion.TryGetValue(version, out ISaveMigration migration))
                {
                    throw new InvalidOperationException(
                        $"Missing save migration step from schema version {version}.");
                }

                payload = migration.MigratePayload(payload);
                version = migration.ToVersion;
            }

            return new SaveEnvelope
            {
                SchemaVersion = CurrentSchemaVersion,
                SaveId = envelope.SaveId,
                CampaignName = envelope.CampaignName,
                GameDateIso = envelope.GameDateIso,
                SavedAtUtcIso = envelope.SavedAtUtcIso,
                IsAutoSave = envelope.IsAutoSave,
                PayloadJson = payload
            };
        }
    }
}
