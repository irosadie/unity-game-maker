using System;
using System.IO;
using System.Text.RegularExpressions;
using Example.Data.Progress;
using Example.Domain.Delivery;
using Example.Domain.Progress;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Example.Tests.EditMode
{
    public sealed class JsonProgressRepositoryTests
    {
        private string _dir;
        private string MainPath => Path.Combine(_dir, "progress.json");

        [SetUp]
        public void SetUp() => _dir = Path.Combine(Path.GetTempPath(), "ao-" + Guid.NewGuid());

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        private JsonProgressRepository SaveStars(params int[] stars)
        {
            var repo = new JsonProgressRepository(_dir);
            foreach (var s in stars)
            {
                var p = repo.Load();
                p.RecordStars("m1", s);
                repo.Save(p);
            }
            return repo;
        }

        [Test]
        public void SurvivesRestart()
        {
            SaveStars(2);
            Assert.That(new JsonProgressRepository(_dir).Load().BestStars["m1"], Is.EqualTo(2));
        }

        [Test]
        public void MissingFileStartsEmpty() =>
            Assert.That(new JsonProgressRepository(_dir).Load().BestStars, Is.Empty);

        [Test]
        public void CorruptFileFallsBackToBackupAndIsKept()
        {
            var repo = SaveStars(1, 2);
            File.WriteAllText(MainPath, "{ broken");
            LogAssert.Expect(LogType.Warning, new Regex("Unreadable save"));
            Assert.That(repo.Load().BestStars["m1"], Is.EqualTo(1));
            Assert.That(File.Exists(MainPath + ".corrupt"), Is.True);
        }

        [Test]
        public void CrashBeforeRenameStillLoadsBackup()
        {
            var repo = SaveStars(1, 2);
            File.Delete(MainPath);
            Assert.That(repo.Load().BestStars["m1"], Is.EqualTo(1));
        }

        [Test]
        public void WorseResultDoesNotReplaceBest()
        {
            var repo = SaveStars(3);
            var session = new DeliverySession(new DeliveryMission("m1", 60, 360, 420, 510));
            session.RegisterViolation();
            session.Arrive();
            new SaveDeliveryResultUseCase(repo).Execute(session, 60f, "2026-12-24");
            Assert.That(repo.Load().BestStars["m1"], Is.EqualTo(3));
        }
    }
}
