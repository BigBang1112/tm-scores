using System.Collections;
using System.IO.Compression;
using TmScores.Serialization;

namespace TmScores;

public sealed class ChallengeScores : IScores, ICollection<Scores>
{
    private const byte DefaultVersion = 7;

    private byte version = DefaultVersion;
    private List<Scores> challengeScores = [];
    private List<Scores> groupScores = [];

    /// <summary>
    /// Version of the format, 7 for TrackMania Forever (default) and 8 for ManiaPlanet 3. Only version 8 has <see cref="HighScore.FilePath"/> and <see cref="HighScore.GhostUrl"/>. The version isn't stored in the file.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The version isn't 7 or 8.</exception>
    public byte Version
    {
        get => version;
        set
        {
            if (value is not 7 and not 8)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "Version must be 7 (TrackMania Forever) or 8 (ManiaPlanet 3).");
            }

            version = value;
        }
    }

    public DateTimeOffset? Timestamp { get; }

    /// <summary>
    /// Scores of the player's groups, stored after the zones. The zones are the items of this collection.
    /// </summary>
    public List<Scores> GroupScores { get => groupScores; set => groupScores = value; }

    public int Count => challengeScores.Count;

    bool ICollection<Scores>.IsReadOnly => false;

    public ChallengeScores() { }

    private ChallengeScores(DateTimeOffset? timestamp)
    {
        Timestamp = timestamp;
    }

    public static ChallengeScores Deserialize(string fileName) => Deserialize(fileName, DefaultVersion);

    /// <inheritdoc cref="Deserialize(Stream, byte)"/>
    public static ChallengeScores Deserialize(string fileName, byte version)
    {
        using var fs = File.OpenRead(fileName);
        return Deserialize(fs, version);
    }

    public static ChallengeScores Deserialize(Stream stream) => Deserialize(stream, DefaultVersion);

    /// <summary>
    /// Reads gzip-compressed scores in the format of the given <see cref="Version"/>, which can't be detected from the file.
    /// </summary>
    public static ChallengeScores Deserialize(Stream stream, byte version)
    {
        ArgumentNullException.ThrowIfNull(stream);

        var timestamp = DeserializationUtils.GetGzipTimestamp(stream);

        using var gz = new GZipStream(stream, CompressionMode.Decompress, leaveOpen: true);
        using var r = new ScoresReader(gz);
        var rw = new ScoresReaderWriter(r);

        var scores = new ChallengeScores(timestamp) { Version = version };
        scores.ReadWrite(rw);
        return scores;
    }

    public static ChallengeScores DeserializeRaw(string fileName) => DeserializeRaw(fileName, DefaultVersion);

    /// <inheritdoc cref="DeserializeRaw(Stream, byte)"/>
    public static ChallengeScores DeserializeRaw(string fileName, byte version)
    {
        using var fs = File.OpenRead(fileName);
        return DeserializeRaw(fs, version);
    }

    public static ChallengeScores DeserializeRaw(Stream stream) => DeserializeRaw(stream, DefaultVersion);

    /// <summary>
    /// Reads uncompressed scores in the format of the given <see cref="Version"/>, which can't be detected from the file.
    /// </summary>
    public static ChallengeScores DeserializeRaw(Stream stream, byte version)
    {
        ArgumentNullException.ThrowIfNull(stream);

        using var r = new ScoresReader(stream);
        var rw = new ScoresReaderWriter(r);

        var scores = new ChallengeScores { Version = version };
        scores.ReadWrite(rw);
        return scores;
    }

    public void Serialize(string fileName)
    {
        using var fs = File.Create(fileName);
        Serialize(fs);
    }

    public void Serialize(Stream stream)
    {
        using var gz = new GZipStream(stream, CompressionLevel.SmallestSize, leaveOpen: true);
        SerializeRaw(gz);
    }

    public void SerializeRaw(string fileName)
    {
        using var fs = File.Create(fileName);
        SerializeRaw(fs);
    }

    public void SerializeRaw(Stream stream)
    {
        using var w = new ScoresWriter(stream);
        var rw = new ScoresReaderWriter(w);

        ReadWrite(rw);
    }

    public void ReadWrite(ScoresReaderWriter rw)
    {
        rw.Version = version;

        rw.ListReadableWritable(ref challengeScores, lengthPrefixAsByte: true);
        rw.ListReadableWritable(ref groupScores, lengthPrefixAsByte: true);
    }

    public Scores GetLeagueByName(string name)
    {
        return challengeScores.FirstOrDefault(x => x.LeagueName == name)
            ?? throw new ArgumentException($"No league with name '{name}' found.");
    }

    public Scores this[int index] => challengeScores[index];
    public Scores this[string name] => GetLeagueByName(name);

    public void Add(Scores item) => challengeScores.Add(item);
    public void Clear() => challengeScores.Clear();
    public bool Contains(Scores item) => challengeScores.Contains(item);
    public void CopyTo(Scores[] array, int arrayIndex) => challengeScores.CopyTo(array, arrayIndex);
    public bool Remove(Scores item) => challengeScores.Remove(item);
    public IEnumerator<Scores> GetEnumerator() => challengeScores.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public override string ToString()
    {
        return $"ChallengeScores ({challengeScores.Count} leagues)";
    }
}
