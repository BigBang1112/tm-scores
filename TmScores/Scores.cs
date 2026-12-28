using TmScores.Serialization;

namespace TmScores;

public sealed class Scores : IReadableWritable
{
    private string leagueName = string.Empty;
    private RecordUnit<int>[] skillpoints = [];
    private HighScore[] highScores = [];

    public string LeagueName { get => leagueName; set => leagueName = value; }
    public RecordUnit<int>[] Skillpoints { get => skillpoints; set => skillpoints = value; }

    /// <summary>
    /// Which score in <see cref="Skillpoints"/> is the best. When <see langword="null"/>, <see cref="ScoreOrder.HighestFirst"/> is written for <see cref="GeneralScores"/> and <see cref="ScoreOrder.LowestFirst"/> for map scores.
    /// </summary>
    public ScoreOrder? SkillpointsOrder { get; set; }

    public HighScore[] HighScores { get => highScores; set => highScores = value; }
    public int TotalCount => skillpoints.Sum(x => x.Count);

    public void ReadWrite(ScoresReaderWriter rw)
    {
        rw.String(ref leagueName);

        // Always written as true like the original files, even for an empty ranking. The game would keep its old ranking otherwise
        var hasRecordUnits = rw.IsGeneralScores || rw.Boolean(true);

        if (hasRecordUnits)
        {
            var order = SkillpointsOrder ?? (rw.IsGeneralScores ? ScoreOrder.HighestFirst : ScoreOrder.LowestFirst);
            rw.RecordsBuffer(ref skillpoints, ref order);

            if (rw.Reader is not null)
            {
                SkillpointsOrder = order;
            }
        }

        // Always written as 4 bytes like the original files, narrower integers can't hold -1 and -2 safely
        var (sizeOfRanksInt, sizeOfScoresInt) = rw.Reader?.ReadSizesMask2() ?? (4, 4);
        rw.Writer?.WriteSizesMask2(sizeOfRanksInt, sizeOfScoresInt);

        var highScoreCount = rw.Int32(highScores.Length);

        if (highScoreCount == 0)
        {
            highScores = [];
            return;
        }

        Span<int> ranks = rw.IntBuffer(highScores.Select(x => x.Rank), highScoreCount, sizeOfRanksInt);
        Span<int> times = rw.IntBuffer(highScores.Select(x => x.Score), highScoreCount, sizeOfScoresInt);

        Span<string> logins = rw.Writer is not null ? highScores.Select(x => x.Login).ToArray() : new string[highScoreCount];
        for (var i = 0; i < highScoreCount; i++)
        {
            logins[i] = rw.String(logins[i]);
        }

        Span<string> nicknames = rw.Writer is not null ? highScores.Select(x => x.Nickname).ToArray() : new string[highScoreCount];
        for (var i = 0; i < highScoreCount; i++)
        {
            nicknames[i] = rw.String(nicknames[i]);
        }

        Span<string?> filePaths = [];
        Span<string?> ghostUrls = [];

        if (rw.Version >= 8)
        {
            filePaths = rw.Writer is not null ? highScores.Select(x => x.FilePath).ToArray() : new string[highScoreCount];
            for (var i = 0; i < highScoreCount; i++)
            {
                filePaths[i] = rw.String(filePaths[i]);
            }

            ghostUrls = rw.Writer is not null ? highScores.Select(x => x.GhostUrl).ToArray() : new string[highScoreCount];
            for (var i = 0; i < highScoreCount; i++)
            {
                ghostUrls[i] = rw.String(ghostUrls[i]);
            }
        }

        if (rw.Reader is not null)
        {
            highScores = new HighScore[highScoreCount];

            for (var i = 0; i < highScoreCount; i++)
            {
                highScores[i] = new(ranks[i], times[i], logins[i], nicknames[i],
                    filePaths.Length > 0 ? filePaths[i] : null,
                    ghostUrls.Length > 0 ? ghostUrls[i] : null);
            }
        }
    }

    public override string ToString()
    {
        return $"Scores ({leagueName}, {skillpoints.Length} unique scores, {highScores.Length} high scores)";
    }
}
