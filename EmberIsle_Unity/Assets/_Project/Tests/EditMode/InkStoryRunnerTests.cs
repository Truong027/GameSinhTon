using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using EmberIsle.Narrative;

namespace EmberIsle.Tests.EditMode
{
    public sealed class InkStoryRunnerTests
    {
        [Test]
        public void EmberIsleStory_HasZeroDeadEnds_AndAllThreeEndingsAreReachable()
        {
            string inkPath = Path.Combine(Application.dataPath, "_Project/Narrative/emberisle_story.ink");
            Assert.IsTrue(File.Exists(inkPath), $"Missing Ink story at {inkPath}");

            var runner = new InkStoryRunner();
            runner.Load(File.ReadAllText(inkPath));

            bool valid = runner.ValidateNoDeadEnds(out List<string> errors);
            Assert.IsTrue(valid, string.Join("\n", errors));

            // Exercise all 3 ending branches from ancient_conduit_gate
            string[] expectedEndings =
            {
                "ending_flare_rescue",
                "ending_conduit_awakening",
                "ending_island_sovereign"
            };

            for (int i = 0; i < expectedEndings.Length; i++)
            {
                InkKnotNode gate = runner.StartKnot("ancient_conduit_gate");
                Assert.IsNotNull(gate);
                InkKnotNode ending = runner.Choose(i);
                Assert.IsNotNull(ending);
                Assert.AreEqual(expectedEndings[i], ending.EndingId);
            }
        }
    }
}
