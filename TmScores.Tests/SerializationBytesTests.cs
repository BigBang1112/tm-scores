using System.IO.Compression;

namespace TmScores.Tests;

public class SerializationBytesTests
{
    [Theory]
    [InlineData("UnitedRace104085.gz")]
    [InlineData("UnitedRace123213.gz")]
    [InlineData("TMCanyon132.gz")]
    [InlineData("TMStadium443.gz")]
    [InlineData("TMStadium100589.gz")]
    [InlineData("TMStadium129055.gz")]
    [InlineData("TMValley104088.gz")]
    [InlineData("LTMCanyon443.gz")]
    public void CampaignScores_SameBytesAsOriginal(string fileName)
        => AssertSameBytes(fileName, CampaignScores.DeserializeRaw);

    [Theory]
    [InlineData("BeySZdnfuSh4nHY5xztiXLmlrXe.gz")]
    public void ChallengeScores_SameBytesAsOriginal(string fileName)
        => AssertSameBytes(fileName, ChallengeScores.DeserializeRaw);

    [Theory]
    [InlineData("General104085.gz")]
    [InlineData("General123213.gz")]
    [InlineData("General100589.gz")]
    [InlineData("General129055.gz")]
    [InlineData("General132.gz")]
    public void GeneralScores_SameBytesAsOriginal(string fileName)
        => AssertSameBytes(fileName, GeneralScores.DeserializeRaw);

    [Theory]
    [InlineData("Multi104085.gz")]
    public void LadderScores_SameBytesAsOriginal(string fileName)
        => AssertSameBytes(fileName, LadderScores.DeserializeRaw);

    [Fact]
    public void ChallengeScores_New_ExpectedBytes()
    {
        var scores = new ChallengeScores
        {
            new Scores { LeagueName = "W", Skillpoints = [new(254, 255), new(-2, 1)] }
        };

        byte[] expected =
        [
            1, // zone count
            1, 0, 0, 0, (byte)'W',
            1, // has the ranking
            15, // 4 byte scores and counts
            1, // lowest first
            2, 0, 0, 0,
            254, 0, 0, 0, 0xFE, 0xFF, 0xFF, 0xFF,
            255, 0, 0, 0, 1, 0, 0, 0,
            15, 0, 0, 0, 0, // no high scores
            0 // group count
        ];

        Assert.Equal(expected, SerializeRaw(scores));
    }

    [Fact]
    public void GeneralScores_New_ExpectedBytes()
    {
        var scores = new GeneralScores
        {
            new Scores { LeagueName = "W", Skillpoints = [new(254, 1)] }
        };

        byte[] expected =
        [
            5, // version
            1, // league count
            1, 0, 0, 0, (byte)'W',
            15,
            0, // highest first
            1, 0, 0, 0,
            254, 0, 0, 0,
            1, 0, 0, 0,
            15, 0, 0, 0, 0
        ];

        Assert.Equal(expected, SerializeRaw(scores));
    }

    [Fact]
    public void CampaignScores_New_OrderByRankingType()
    {
        var scores = new CampaignScores
        {
            new CampaignLeague
            {
                ChallengeScores = [new("map") { new Scores { Skillpoints = [new(1000, 1)] } }],
                MedalLeagues = [new("World") { new CampaignMedalPlayMode(PlayMode.Race, [new(255, 1)]) }]
            }
        };

        var output = CampaignScores.DeserializeRaw(new MemoryStream(SerializeRaw(scores)));

        Assert.Equal(ScoreOrder.LowestFirst, output[0].ChallengeScores[0][0].SkillpointsOrder);
        Assert.Equal(ScoreOrder.HighestFirst, output[0].MedalLeagues[0][0].Order);
        Assert.Equal(255, output[0].MedalLeagues[0][0][0].Score);
    }

    [Fact]
    public void Order_Custom_IsKept()
    {
        var scores = new ChallengeScores
        {
            new Scores { Skillpoints = [new(500, 1), new(100, 1)], SkillpointsOrder = ScoreOrder.HighestFirst }
        };

        var output = ChallengeScores.DeserializeRaw(new MemoryStream(SerializeRaw(scores)));

        Assert.Equal(ScoreOrder.HighestFirst, output[0].SkillpointsOrder);
    }

    [Fact]
    public void ChallengeScores_EmptyRanking_ExpectedBytes()
    {
        var scores = new ChallengeScores { new Scores { LeagueName = "W" } };

        byte[] expected =
        [
            1, // zone count
            1, 0, 0, 0, (byte)'W',
            1, // has the ranking
            15, 1, 0, 0, 0, 0, // empty ranking, lowest first
            15, 0, 0, 0, 0, // no high scores
            0 // group count
        ];

        Assert.Equal(expected, SerializeRaw(scores));
    }

    [Fact]
    public void ChallengeScores_NoRanking_IsRead()
    {
        byte[] bytes = [1, 1, 0, 0, 0, (byte)'W', 0, 15, 0, 0, 0, 0, 0];

        var scores = ChallengeScores.DeserializeRaw(new MemoryStream(bytes));

        Assert.Equal("W", scores[0].LeagueName);
        Assert.Empty(scores[0].Skillpoints);
    }

    [Fact]
    public void HighScores_SpecialValues_AreKept()
    {
        var scores = new ChallengeScores
        {
            new Scores { HighScores = [new(1, 254, "a", "A"), new(254, 255, "b", "B"), new(255, 30000, "c", "C"), new(256, -1, "d", "D"), new(257, -2, "e", "E")] }
        };

        var output = ChallengeScores.DeserializeRaw(new MemoryStream(SerializeRaw(scores)));

        Assert.Equal([1, 254, 255, 256, 257], output[0].HighScores.Select(x => x.Rank));
        Assert.Equal([254, 255, 30000, -1, -2], output[0].HighScores.Select(x => x.Score));
    }

    [Theory]
    [InlineData(7, new byte[0])]
    [InlineData(8, new byte[] { 1, 0, 0, 0, (byte)'F', 1, 0, 0, 0, (byte)'U' })]
    public void ChallengeScores_Version_ExpectedBytes(byte version, byte[] ghostBytes)
    {
        var scores = new ChallengeScores
        {
            new Scores { LeagueName = "W", HighScores = [new(1, 1112, "L", "N", "F", "U")] }
        };
        scores.Version = version;

        byte[] expected =
        [
            1, // zone count
            1, 0, 0, 0, (byte)'W',
            1, // has the ranking
            15, 1, 0, 0, 0, 0, // empty ranking, lowest first
            15, 1, 0, 0, 0, // one high score
            1, 0, 0, 0,
            88, 4, 0, 0,
            1, 0, 0, 0, (byte)'L',
            1, 0, 0, 0, (byte)'N',
            .. ghostBytes, // file path and ghost URL
            0 // group count
        ];

        Assert.Equal(expected, SerializeRaw(scores));
    }

    [Fact]
    public void ChallengeScores_Groups_AreRead()
    {
        var scores = ChallengeScores.Deserialize(Path.Combine("Files", "BeySZdnfuSh4nHY5xztiXLmlrXe.gz"));

        var group = Assert.Single(scores.GroupScores);
        Assert.Equal("$03c1cc Solo", group.LeagueName);
    }

    private static void AssertSameBytes(string fileName, Func<Stream, IScores> deserializeRaw)
    {
        using var original = new MemoryStream();

        using (var gz = new GZipStream(File.OpenRead(Path.Combine("Files", fileName)), CompressionMode.Decompress))
        {
            gz.CopyTo(original);
        }

        original.Position = 0;
        var scores = deserializeRaw(original);

        Assert.Equal(original.Length, original.Position);
        Assert.Equal(original.ToArray(), SerializeRaw(scores));
    }

    private static byte[] SerializeRaw(IScores scores)
    {
        using var ms = new MemoryStream();
        scores.SerializeRaw(ms);
        return ms.ToArray();
    }
}
