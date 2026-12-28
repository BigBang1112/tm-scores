namespace TmScores;

public enum ScoreOrder : byte
{
    /// <summary>
    /// The highest score is the best, like medals and skill points.
    /// </summary>
    HighestFirst = 0,

    /// <summary>
    /// The lowest score is the best, like map times.
    /// </summary>
    LowestFirst = 1
}
