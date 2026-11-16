using System.Buffers.Binary;
using System.Text;

namespace PZSE.Client.Binary;

public sealed class PlayerBlobReader
{
    private int _position = 0;

    public ReadOnlyMemory<byte> Bytes { get; }

    public PlayerBlobReader(ReadOnlyMemory<byte> bytes, int position = 0)
    {
        Bytes = bytes;
        Position = position;
    }

    public int Position
    {
        get => _position;
        set
        {
            if (value < 0 || value > Bytes.Length)
            {
                throw new BinaryReadException($"Position {value} out of bounds", _position);
            }

            _position = value;
        }
    }

    public int Length => Bytes.Length;

    public int Remaining => Bytes.Length - _position;

    public bool EndOfStream => _position >= Bytes.Length;

    /// <summary>
    /// Проверяет, достаточно ли данных; запоминает начальную позицию; передвигает курсор; возвращает начальную позицию.
    /// </summary>
    /// <param name="count"></param>
    /// <returns></returns>
    /// <exception cref="BinaryReadException"></exception>
    private int Require(int count)
    {
        if (count < 0 || count > Remaining)
        {
            throw new BinaryReadException(
                $"Unexpected end of buffer: needed {count} byte(s) " +
                $"at offset {_position}, only {Remaining} remaining",
                _position);
        }

        int start = _position;
        _position += count;

        return start;
    }

    // ByteBuffer.get() — signed 8-bit
    public sbyte ReadInt8()
    {
        int start = Require(1);
        return unchecked((sbyte)Bytes.Span[start]);
    }

    // ByteBuffer.get() interpreted as unsigned
    public byte ReadUInt8()
    {
        int start = Require(1);
        return Bytes.Span[start];
    }

    // input.get() != 0
    public bool ReadBoolean()
    {
        return ReadInt8() != 0;
    }

    // ByteBuffer.getShort()
    public short ReadInt16()
    {
        int start = Require(2);
        return BinaryPrimitives.ReadInt16BigEndian(Bytes.Span.Slice(start, 2));
    }

    public ushort ReadUInt16()
    {
        int start = Require(2);
        return BinaryPrimitives.ReadUInt16BigEndian(Bytes.Span.Slice(start, 2));
    }

    // ByteBuffer.getInt()
    public int ReadInt32()
    {
        int start = Require(4);
        return BinaryPrimitives.ReadInt32BigEndian(Bytes.Span.Slice(start, 4));
    }

    public uint ReadUInt32()
    {
        int start = Require(4);
        return BinaryPrimitives.ReadUInt32BigEndian(Bytes.Span.Slice(start, 4));
    }

    // ByteBuffer.getLong()
    public long ReadInt64()
    {
        int start = Require(8);
        return BinaryPrimitives.ReadInt64BigEndian(Bytes.Span.Slice(start, 8));
    }

    // ByteBuffer.getFloat()
    public float ReadSingle()
    {
        int start = Require(4);
        return BinaryPrimitives.ReadSingleBigEndian(Bytes.Span.Slice(start, 4));
    }

    // ByteBuffer.getDouble()
    public double ReadDouble()
    {
        int start = Require(8);
        return BinaryPrimitives.ReadDoubleBigEndian(Bytes.Span.Slice(start, 8));
    }

    // ByteBuffer.getChar()
    public char ReadChar()
    {
        int start = Require(2);
        return (char)BinaryPrimitives.ReadUInt16BigEndian(Bytes.Span.Slice(start, 2));
    }

    public ReadOnlyMemory<byte> ReadBytes(int count)
    {
        int start = Require(count);
        return Bytes.Slice(start, count);
    }

    // GameWindow.ReadString(ByteBuffer)
    // int16 byte-length followed by UTF-8 bytes
    public string ReadString()
    {
        short numBytes = ReadInt16();
        if (numBytes <= 0) return string.Empty;
        ReadOnlyMemory<byte> bytes = ReadBytes(numBytes);
        return Encoding.UTF8.GetString(bytes.Span);
    }

    // Reads count UTF-16 code units
    public string ReadUtf16String(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);

        char[] chars = new char[count];

        for (int i = 0; i < count; i++)
        {
            chars[i] = ReadChar();
        }

        return new string(chars);
    }
}

public sealed class BinaryReadException(string message, int offset) : Exception(message)
{
    public int Offset { get; } = offset;
}