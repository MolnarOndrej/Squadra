using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Squadra.Tests
{
    /// <summary>
    /// Dodge Practice is flown beside the base, so what both scenes show of the place has to be the same: the sky and the
    /// light it gives, the star's light and the rim light, and the meteor shower. The base's builder makes these in both,
    /// but each scene keeps its own values from then on. A value tuned in one of them has to be brought to the other.
    /// </summary>
    [Category("Conventions")]
    public class BaseOrbitTests
    {
        const string Base = "Assets/Squadra/HomeBase/Scenes/HomeBase.unity";
        const string Practice = "Assets/Squadra/DodgePractice/Scenes/DodgePractice.unity";

        // One object of a scene's file: its id and its lines, from "--- !u!<class> &<id>" on.
        static readonly Regex Object = new Regex(@"^--- !u!\d+ &(?<id>-?\d+).*\n(?<lines>(?:(?!--- ).*\n?)*)", RegexOptions.Multiline);

        // What names another object of the same scene, whose id differs from scene to scene.
        static readonly Regex Reference = new Regex(@"\{fileID: -?\d+\}");

        [Test]
        public void Both_scenes_have_the_sky_and_the_light_it_gives_in_common()
        {
            Assert.That(Sky(Practice), Is.EqualTo(Sky(Base)));
        }

        [TestCase("Star Light")]
        [TestCase("Rim Light")]
        [TestCase("Meteor Shower")]
        public void Both_scenes_have_it_in_common(string name)
        {
            Assert.That(Components(Practice, name), Is.EqualTo(Components(Base, name)));
        }

        static string Sky(string scene)
        {
            foreach (Match found in Objects(scene))
            {
                string lines = found.Groups["lines"].Value;
                if (lines.StartsWith("RenderSettings:")) return Comparable(lines);
            }

            Assert.Fail(scene + " has no render settings.");
            return null;
        }

        // The components of the scene's one object of that name, with their values.
        static List<string> Components(string scene, string name)
        {
            string id = null;
            foreach (Match found in Objects(scene))
            {
                string lines = found.Groups["lines"].Value;
                if (!lines.StartsWith("GameObject:") || !lines.Contains("\n  m_Name: " + name + "\n")) continue;

                Assert.That(id, Is.Null, scene + " has more than one " + name + ".");
                id = found.Groups["id"].Value;
            }

            Assert.That(id, Is.Not.Null, scene + " has no " + name + ".");
            var components = new List<string>();
            foreach (Match found in Objects(scene))
            {
                string lines = found.Groups["lines"].Value;
                if (lines.Contains("\n  m_GameObject: {fileID: " + id + "}\n")) components.Add(Comparable(lines));
            }

            components.Sort(string.CompareOrdinal);
            return components;
        }

        static MatchCollection Objects(string scene) => Object.Matches(File.ReadAllText(scene).Replace("\r\n", "\n"));

        static string Comparable(string lines) => Reference.Replace(lines, "{an object of the scene}");
    }
}
