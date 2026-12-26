using Example.Domain.Delivery;
using Example.Domain.Progress;
using NUnit.Framework;

namespace Example.Tests.EditMode
{
    public sealed class LevelTests
    {
        [Test]
        public void ALevelOpensWhenTheOneBeforeItWasDelivered()
        {
            var levels = new[] { "one", "two" };
            var progress = new PlayerProgress();
            Assert.That(progress.IsUnlocked(levels, 0), Is.True);
            Assert.That(progress.IsUnlocked(levels, 1), Is.False);
            progress.RecordStars("one", 1);
            Assert.That(progress.IsUnlocked(levels, 1), Is.True);
            Assert.That(progress.IsUnlocked(levels, 2), Is.False);
        }

        [Test]
        public void ATicketTellsWhatItCost()
        {
            var ticket = new Ticket(false, 25, 10, 0, 400.5, 403.9, 436);
            Assert.That(ticket.CoinsAfter, Is.Zero);
            Assert.That(ticket.MinutesLeftBefore, Is.EqualTo(36));
            Assert.That(ticket.MinutesLost, Is.EqualTo(3));
        }
    }
}
