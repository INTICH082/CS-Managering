using System;
using NUnit.Framework;
using CSManager.Core.Events;
using CSManager.Core.Persistence;
using CSManager.Core.Random;

namespace CSManager.Tests.EditMode
{
    public sealed class CoreInfrastructureTests
    {
        private sealed class DummyEvent : IDomainEvent
        {
            public int Value { get; }
            public DummyEvent(int value) => Value = value;
        }

        private sealed class V1ToV2Migration : ISaveMigration
        {
            public int FromVersion => 1;
            public int ToVersion => 2;
            public string MigratePayload(string payloadJson) => payloadJson + "|v2";
        }

        private sealed class V2ToV3Migration : ISaveMigration
        {
            public int FromVersion => 2;
            public int ToVersion => 3;
            public string MigratePayload(string payloadJson) => payloadJson + "|v3";
        }

        [Test]
        public void DomainEventBus_SubscribePublishAndDispose()
        {
            var bus = new DomainEventBus();
            int sum = 0;

            IDisposable sub = bus.Subscribe<DummyEvent>(e => sum += e.Value);
            bus.Publish(new DummyEvent(5));
            sub.Dispose();
            bus.Publish(new DummyEvent(10));

            Assert.AreEqual(5, sum);
        }

        [Test]
        public void SeededRandom_IsDeterministicForSameSeed()
        {
            var rngA = new SeededRandom(123456UL);
            var rngB = new SeededRandom(123456UL);

            for (int i = 0; i < 100; i++)
            {
                Assert.AreEqual(rngA.Range(0, 1000), rngB.Range(0, 1000));
                Assert.AreEqual(rngA.NextDouble(), rngB.NextDouble());
            }
        }

        [Test]
        public void SaveMigrationPipeline_UpgradesSequentially()
        {
            var pipeline = new SaveMigrationPipeline(3, new ISaveMigration[]
            {
                new V1ToV2Migration(),
                new V2ToV3Migration()
            });

            var envelope = new SaveEnvelope
            {
                SchemaVersion = 1,
                PayloadJson = "base"
            };

            SaveEnvelope migrated = pipeline.MigrateToCurrent(envelope);

            Assert.AreEqual(3, migrated.SchemaVersion);
            Assert.AreEqual("base|v2|v3", migrated.PayloadJson);
        }
    }
}
