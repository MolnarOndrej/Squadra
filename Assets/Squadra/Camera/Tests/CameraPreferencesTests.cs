using NUnit.Framework;
using Squadra.Viewpoint;

namespace Squadra.Tests
{
    /// <summary>
    /// Exercises the player's camera choices in Settings: the range of the sensitivities, how hard each
    /// screen shake choice shakes, and that a saved choice comes back as the one that was saved.
    /// </summary>
    public class CameraPreferencesTests
    {
        [TestCase(0.0, 0.25)]
        [TestCase(-3.0, 0.25)]
        [TestCase(0.25, 0.25)]
        [TestCase(1.0, 1.0)]
        [TestCase(1.37, 1.37)]
        [TestCase(2.0, 2.0)]
        [TestCase(50.0, 2.0)]
        public void A_sensitivity_stays_between_a_quarter_and_twice_the_standard(double asked, double kept)
        {
            Assert.AreEqual(kept, CameraPreferences.ClampSensitivity(asked));
        }

        [Test]
        public void A_sensitivity_that_is_no_number_is_the_standard_one()
        {
            Assert.AreEqual(CameraPreferences.StandardSensitivity, CameraPreferences.ClampSensitivity(double.NaN));
        }

        [Test]
        public void Off_never_shakes_standard_shakes_as_tuned_and_immersive_shakes_by_its_own_strength()
        {
            Assert.AreEqual(0, CameraPreferences.ShakeStrength(ScreenShake.Off, 2));
            Assert.AreEqual(1, CameraPreferences.ShakeStrength(ScreenShake.Standard, 2));
            Assert.AreEqual(2, CameraPreferences.ShakeStrength(ScreenShake.Immersive, 2));
            Assert.AreEqual(3.5, CameraPreferences.ShakeStrength(ScreenShake.Immersive, 3.5));
        }

        [Test]
        public void The_choices_are_listed_from_none_to_the_strongest()
        {
            CollectionAssert.AreEqual(new[] { ScreenShake.Off, ScreenShake.Standard, ScreenShake.Immersive },
                CameraPreferences.Shakes);
        }

        [TestCase(ScreenShake.Off, "Off", "off")]
        [TestCase(ScreenShake.Standard, "Standard", "standard")]
        [TestCase(ScreenShake.Immersive, "Immersive", "immersive")]
        public void Each_choice_has_its_name_and_comes_back_from_its_saved_text(ScreenShake shake, string name, string key)
        {
            Assert.AreEqual(name, CameraPreferences.NameOf(shake));
            Assert.AreEqual(key, CameraPreferences.KeyOf(shake));
            Assert.AreEqual(shake, CameraPreferences.FromKey(key));
        }

        [TestCase("")]
        [TestCase(null)]
        [TestCase("Immersive")]
        [TestCase("violent")]
        public void Nothing_saved_or_an_unknown_text_is_the_standard_shake(string key)
        {
            Assert.AreEqual(ScreenShake.Standard, CameraPreferences.FromKey(key));
        }
    }
}
