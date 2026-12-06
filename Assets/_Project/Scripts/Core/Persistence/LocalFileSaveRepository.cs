using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace CSManager.Core.Persistence
{
    public sealed class SaveSlotSummary
    {
        public string SaveId { get; set; }
        public string CampaignName { get; set; }
        public string GameDateIso { get; set; }
        public string SavedAtUtcIso { get; set; }
        public bool IsAutoSave { get; set; }
        public int SchemaVersion { get; set; }
        public string FilePath { get; set; }
    }

    /// <summary>
    /// File-system save repository with atomic write (.tmp -> replace) and versioned migration support.
    /// </summary>
    public sealed class LocalFileSaveRepository
    {
        private readonly string _savesDirectory;
        private readonly ISaveSerializer _serializer;
        private readonly SaveMigrationPipeline _migrationPipeline;

        public string SavesDirectory => _savesDirectory;

        public LocalFileSaveRepository(
            string savesDirectory,
            ISaveSerializer serializer,
            SaveMigrationPipeline migrationPipeline)
        {
            if (string.IsNullOrWhiteSpace(savesDirectory))
            {
                throw new ArgumentException("Saves directory cannot be empty.", nameof(savesDirectory));
            }

            _savesDirectory = savesDirectory;
            _serializer = serializer ?? throw new ArgumentNullException(nameof(serializer));
            _migrationPipeline = migrationPipeline ?? throw new ArgumentNullException(nameof(migrationPipeline));
        }

        public string Save<TPayload>(
            string saveId,
            string campaignName,
            string gameDateIso,
            bool isAutoSave,
            TPayload payload)
        {
            if (string.IsNullOrWhiteSpace(saveId))
            {
                throw new ArgumentException("SaveId cannot be empty.", nameof(saveId));
            }

            Directory.CreateDirectory(_savesDirectory);

            string safeId = SanitizeFileName(saveId);
            string targetPath = Path.Combine(_savesDirectory, safeId + ".csmsave.json");
            string tempPath = targetPath + ".tmp";

            string payloadJson = _serializer.Serialize(payload);
            var envelope = new SaveEnvelope
            {
                SchemaVersion = _migrationPipeline.CurrentSchemaVersion,
                SaveId = safeId,
                CampaignName = campaignName ?? "Unnamed Campaign",
                GameDateIso = gameDateIso ?? string.Empty,
                SavedAtUtcIso = DateTime.UtcNow.ToString("O"),
                IsAutoSave = isAutoSave,
                PayloadJson = payloadJson
            };

            string envelopeJson = _serializer.Serialize(envelope);
            File.WriteAllText(tempPath, envelopeJson, Encoding.UTF8);

            if (File.Exists(targetPath))
            {
                File.Delete(targetPath);
            }

            File.Move(tempPath, targetPath);
            return targetPath;
        }

        public TPayload Load<TPayload>(string saveId)
        {
            string safeId = SanitizeFileName(saveId);
            string targetPath = Path.Combine(_savesDirectory, safeId + ".csmsave.json");
            if (!File.Exists(targetPath))
            {
                throw new FileNotFoundException($"Save file not found: {targetPath}", targetPath);
            }

            string envelopeJson = File.ReadAllText(targetPath, Encoding.UTF8);
            SaveEnvelope envelope = _serializer.Deserialize<SaveEnvelope>(envelopeJson);
            SaveEnvelope current = _migrationPipeline.MigrateToCurrent(envelope);
            return _serializer.Deserialize<TPayload>(current.PayloadJson);
        }

        public IReadOnlyList<SaveSlotSummary> ListSlots()
        {
            if (!Directory.Exists(_savesDirectory))
            {
                return Array.Empty<SaveSlotSummary>();
            }

            string[] files = Directory.GetFiles(_savesDirectory, "*.csmsave.json", SearchOption.TopDirectoryOnly);
            var list = new List<SaveSlotSummary>(files.Length);

            for (int i = 0; i < files.Length; i++)
            {
                try
                {
                    string json = File.ReadAllText(files[i], Encoding.UTF8);
                    SaveEnvelope env = _serializer.Deserialize<SaveEnvelope>(json);
                    if (env == null) continue;

                    list.Add(new SaveSlotSummary
                    {
                        SaveId = env.SaveId,
                        CampaignName = env.CampaignName,
                        GameDateIso = env.GameDateIso,
                        SavedAtUtcIso = env.SavedAtUtcIso,
                        IsAutoSave = env.IsAutoSave,
                        SchemaVersion = env.SchemaVersion,
                        FilePath = files[i]
                    });
                }
                catch
                {
                    // Skip corrupted non-readable files when listing slots
                }
            }

            list.Sort((a, b) => string.Compare(b.SavedAtUtcIso, a.SavedAtUtcIso, StringComparison.Ordinal));
            return list;
        }

        public bool Delete(string saveId)
        {
            string safeId = SanitizeFileName(saveId);
            string targetPath = Path.Combine(_savesDirectory, safeId + ".csmsave.json");
            if (!File.Exists(targetPath))
            {
                return false;
            }

            File.Delete(targetPath);
            return true;
        }

        private static string SanitizeFileName(string raw)
        {
            char[] invalid = Path.GetInvalidFileNameChars();
            var sb = new StringBuilder(raw.Length);
            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i];
                bool isInvalid = false;
                for (int j = 0; j < invalid.Length; j++)
                {
                    if (c == invalid[j])
                    {
                        isInvalid = true;
                        break;
                    }
                }
                sb.Append(isInvalid ? '_' : c);
            }
            return sb.ToString();
        }
    }
}
