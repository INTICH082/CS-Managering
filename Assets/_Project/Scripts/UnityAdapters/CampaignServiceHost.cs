using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using CSManager.Core.Persistence;
using CSManager.Core.Time;
using CSManager.Domain.World;
using CSManager.Simulation;
using CSManager.Simulation.Persistence;

namespace CSManager.UnityAdapters
{
    /// <summary>
    /// Unity-side host managing active CampaignSession lifecycle and local disk persistence.
    /// </summary>
    public sealed class CampaignServiceHost : MonoBehaviour
    {
        public const string AutoSaveSlotId = "autosave_latest";

        private LocalFileSaveRepository _saveRepository;

        public CampaignSession ActiveSession { get; private set; }
        public string SavesDirectory { get; private set; }

        public event Action<CampaignSession> SessionChanged;
        public event Action<string> StatusMessageEmitted;

        private void Awake()
        {
            InitializeIfNeeded();
        }

        public void InitializeIfNeeded()
        {
            if (_saveRepository != null)
            {
                return;
            }

            SavesDirectory = Path.Combine(Application.persistentDataPath, "Saves");
            var serializer = new DataContractJsonSaveSerializer();
            var migrations = new SaveMigrationPipeline(
                WorldState.CurrentSchemaVersion,
                new ISaveMigration[]
                {
                    new WorldStateV1ToV2Migration(serializer),
                    new WorldStateV2ToV3Migration(serializer),
                    new WorldStateV3ToV4Migration(serializer),
                    new WorldStateV4ToV5Migration(serializer),
                    new WorldStateV5ToV6Migration(serializer),
                    new WorldStateV6ToV7Migration(serializer),
                    new WorldStateV7ToV8Migration(serializer),
                    new WorldStateV8ToV9Migration(serializer)
                });
            _saveRepository = new LocalFileSaveRepository(SavesDirectory, serializer, migrations);
        }

        public CampaignSession StartNewCampaign(CampaignCreateConfig config)
        {
            InitializeIfNeeded();
            ActiveSession = CampaignSession.CreateNew(config);
            AutoSave();
            SessionChanged?.Invoke(ActiveSession);
            StatusMessageEmitted?.Invoke($"Campaign '{ActiveSession.State.CampaignName}' started ({ActiveSession.CurrentDate}).");
            return ActiveSession;
        }

        public void SaveToSlot(string slotId, bool isAutoSave = false)
        {
            if (ActiveSession == null)
            {
                return;
            }

            InitializeIfNeeded();
            WorldState snapshot = ActiveSession.ExportWorldState();
            _saveRepository.Save(
                slotId,
                snapshot.CampaignName,
                snapshot.CurrentDateIso,
                isAutoSave,
                snapshot);

            if (!isAutoSave)
            {
                StatusMessageEmitted?.Invoke($"Saved to slot '{slotId}'.");
            }
        }

        public void AutoSave()
        {
            SaveToSlot(AutoSaveSlotId, isAutoSave: true);
        }

        public CampaignSession LoadFromSlot(string slotId)
        {
            InitializeIfNeeded();
            WorldState loaded = _saveRepository.Load<WorldState>(slotId);
            ActiveSession = CampaignSession.LoadFromState(loaded);
            SessionChanged?.Invoke(ActiveSession);
            StatusMessageEmitted?.Invoke($"Loaded campaign '{loaded.CampaignName}' ({loaded.CurrentDateIso}).");
            return ActiveSession;
        }

        public IReadOnlyList<SaveSlotSummary> ListSaveSlots()
        {
            InitializeIfNeeded();
            return _saveRepository.ListSlots();
        }

        public bool DeleteSaveSlot(string slotId)
        {
            InitializeIfNeeded();
            return _saveRepository.Delete(slotId);
        }
    }
}
