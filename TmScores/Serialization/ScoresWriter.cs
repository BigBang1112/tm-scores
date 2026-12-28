using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Text;

namespace TmScores.Serialization;

internal sealed class ScoresWriter(Stream output, bool leaveOpen = true)
    : BinaryWriter(output, encoding, leaveOpen)
{
    private static readonly Encoding encoding = Encoding.UTF8;

    public override void Write(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            Write(0);
            return;
        }

        var bytes = encoding.GetBytes(value);
        Write(bytes.Length);
        Write(bytes);
    }

    public void WriteArray<T>(T[]? array, bool lengthPrefixAsByte = false) where T : struct
    {
        var length = array?.Length ?? 0;

        if (lengthPrefixAsByte)
        {
            Write((byte)length);
        }
        else
        {
            Write(length);
        }

        if (array is not null)
        {
            WriteArray(array, length);
        }
    }

    public void WriteArray<T>(T[] array, int length) where T : struct
    {
        Write(MemoryMarshal.AsBytes(array.AsSpan(0, length)));
    }

    public void WriteArray<T>(T[] array, Action<ScoresWriter, T> action, bool lengthPrefixAsByte = false)
    {
        if (lengthPrefixAsByte)
        {
            Write((byte)array.Length);
        }
        else
        {
            Write(array.Length);
        }

        foreach (var item in array)
        {
            action(this, item);
        }
    }

    public void WriteSizesMask2(int sizeOfScoreInt, int sizeOfCountsInt)
    {
        if (sizeOfScoreInt < 1 || sizeOfScoreInt > 4 || sizeOfCountsInt < 1 || sizeOfCountsInt > 4)
        {
            throw new ArgumentException("sizeOfScoreInt and sizeOfCountsInt must be between 1 and 4.");
        }

        var val = (byte)(((sizeOfScoreInt - 1) & 3) | (((sizeOfCountsInt - 1) & 3) << 2));
        Write(val);
    }

    public void WriteIntBuffer(IEnumerable<int> enumerable, int sizeOfInt)
    {
        foreach (var value in enumerable)
        {
            switch (sizeOfInt)
            {
                case 1:
                    Write((byte)value);
                    break;
                case 2:
                    Write((ushort)value);
                    break;
                case 4:
                    Write(value);
                    break;
                default:
                    throw new ArgumentException($"Invalid sizeOfInt: {sizeOfInt}");
            }
        }
    }

    public void WriteRecordsBuffer(RecordUnit<int>[] array, ScoreOrder order)
    {
        // Always 4 bytes like the original files. ManiaPlanet 3 reads 254 and 255 in narrower integers as -2 and -1.
        WriteSizesMask2(sizeof(int), sizeof(int));
        Write((byte)order);
        Write(array.Length);

        Span<byte> data = new byte[array.Length * sizeof(int) * 2];
        var scoreData = data.Slice(0, array.Length * sizeof(int));
        var countData = data.Slice(array.Length * sizeof(int));

        for (var i = 0; i < array.Length; i++)
        {
            BinaryPrimitives.WriteInt32LittleEndian(scoreData.Slice(i * sizeof(int)), array[i].Score);
            BinaryPrimitives.WriteInt32LittleEndian(countData.Slice(i * sizeof(int)), array[i].Count);
        }

        Write(data);
    }
}
