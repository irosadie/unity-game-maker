using Example.Domain.Localization;
using NUnit.Framework;

namespace Example.Tests.EditMode
{
    /// <summary>The tests read the screens in Indonesian; those about English say so themselves.</summary>
    [SetUpFixture]
    public sealed class IndonesianForTests
    {
        private Language _before;

        [OneTimeSetUp]
        public void Choose()
        {
            _before = Loc.Language;
            Loc.Language = Language.Indonesian;
        }

        [OneTimeTearDown]
        public void PutBack() => Loc.Language = _before;
    }
}
