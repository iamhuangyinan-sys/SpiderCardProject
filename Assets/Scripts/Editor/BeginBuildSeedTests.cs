using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class BeginBuildSeedTests
{
    [TestCase("101", 0)]
    [TestCase("102", int.MinValue)]
    [TestCase("103", int.MaxValue)]
    public void SwitchingBuildSeedAndDifficultyKeepsOriginalPreview(string buildId, int seed)
    {
        var preview = Build(buildId, "001", seed);
        Build(buildId == "102" ? "103" : "102", "003", -42);
        var hard = Build(buildId, "004", seed);

        Assert.AreEqual(preview.Count + 1, hard.Count);
        CollectionAssert.AreEqual(preview, hard.Take(preview.Count));
        CollectionAssert.AreEqual(preview, Build(buildId, "001", seed));
    }

    [TestCase("102", 2)]
    [TestCase("103", 1)]
    public void RandomStartingRanksVaryAcrossSeeds(string buildId, int rankCount)
    {
        var cards = new HashSet<CardDef>();
        for (int seed = 0; seed < 16; seed++)
        {
            var extra = Build(buildId, "001", seed)[^1];
            Assert.AreEqual(rankCount, extra.ranks.Count);
            cards.Add(extra);
        }
        Assert.Greater(cards.Count, 1);
    }

    private static List<CardDef> Build(string buildId, string difficultyId, int seed)
    {
        var config = ConfigHelper.Get<BeginBuildConfig>(buildId);
        Assert.IsTrue(BeginBuildHelper.TryBuildForDifficulty(config, difficultyId, seed, out var deck));
        return deck;
    }
}
