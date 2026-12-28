using System.Collections;
using TmScores.Serialization;

namespace TmScores;

public sealed class CampaignMedalPlayMode : IReadableWritable, IReadOnlyCollection<RecordUnit<int>>
{
    private PlayMode playMode;
    private ScoreOrder order = ScoreOrder.HighestFirst;
    private RecordUnit<int>[] medals = [];

    public PlayMode PlayMode { get => playMode; set => playMode = value; }

    /// <summary>
    /// Which medal count is the best. The game files use <see cref="ScoreOrder.HighestFirst"/>.
    /// </summary>
    public ScoreOrder Order { get => order; set => order = value; }

    public int Count => medals.Length;
    public int PlayerCount => medals.Sum(x => x.Count);

    public CampaignMedalPlayMode() { }

    public CampaignMedalPlayMode(PlayMode playMode, RecordUnit<int>[] medals)
    {
        this.playMode = playMode;
        this.medals = medals;
    }

    public void ReadWrite(ScoresReaderWriter rw)
    {
        playMode = (PlayMode)rw.Byte((byte)playMode);
        rw.RecordsBuffer(ref medals, ref order);
    }

    public RecordUnit<int> this[int index] => medals[index];

    public IEnumerator<RecordUnit<int>> GetEnumerator() => ((IEnumerable<RecordUnit<int>>)medals).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    public override string ToString()
    {
        return $"CampaignMedalPlayMode ({playMode}, {medals.Length} unique medal counts)";
    }
}
