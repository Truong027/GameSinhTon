using NUnit.Framework;
using EmberIsle.Core;

namespace EmberIsle.Tests.EditMode
{
    public sealed class DayNightModelTests
    {
        [Test]
        public void Advance_TriggersNightAndThirdNightBloodMoon()
        {
            var model = new DayNightModel(startDay: 1, startNormalizedTime: 0.70f);
            bool enteredNight;
            bool enteredBlood;

            // Day 1 dusk -> night
            model.Advance(20f, dayLengthSeconds: 200f, bloodMoonIntervalDays: 3, out enteredNight, out enteredBlood);
            Assert.IsTrue(enteredNight);
            Assert.IsFalse(enteredBlood);
            Assert.IsTrue(model.IsNight);

            // Advance to Day 3 night (dayLength = 200s -> +1.95 days)
            model.Reset(3, 0.70f);
            model.Advance(20f, dayLengthSeconds: 200f, bloodMoonIntervalDays: 3, out enteredNight, out enteredBlood);
            Assert.IsTrue(enteredNight);
            Assert.IsTrue(enteredBlood);
            Assert.IsTrue(model.IsBloodMoon(3));
        }
    }
}
