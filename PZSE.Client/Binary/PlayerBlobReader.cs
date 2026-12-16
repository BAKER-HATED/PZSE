using System.Buffers.Binary;
using System.Text;
using PZSE.Client.Trace;

namespace PZSE.Client.Binary;

public sealed class PlayerBlobReader
{
    private int _position = 0;

    private TraceCollector? _tracer;
    private bool _suppressTrace;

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
        sbyte value = unchecked((sbyte)Bytes.Span[start]);

        Trace("int8", start, value);
        return value;
    }

    // ByteBuffer.get() interpreted as unsigned
    public byte ReadUInt8()
    {
        int start = Require(1);
        byte value = Bytes.Span[start];

        Trace("uint8", start, value);
        return value;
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
        short value = BinaryPrimitives.ReadInt16BigEndian(Bytes.Span.Slice(start, 2));

        Trace("int16", start, value);
        return value;
    }

    public ushort ReadUInt16()
    {
        int start = Require(2);
        ushort value = BinaryPrimitives.ReadUInt16BigEndian(Bytes.Span.Slice(start, 2));

        Trace("uint16", start, value);
        return value;
    }

    // ByteBuffer.getInt()
    public int ReadInt32()
    {
        int start = Require(4);
        int value = BinaryPrimitives.ReadInt32BigEndian(Bytes.Span.Slice(start, 4));

        Trace("int32", start, value);
        return value;
    }

    public uint ReadUInt32()
    {
        int start = Require(4);
        uint value = BinaryPrimitives.ReadUInt32BigEndian(Bytes.Span.Slice(start, 4));

        Trace("uint32", start, value);
        return value;
    }

    // ByteBuffer.getLong()
    public long ReadInt64()
    {
        int start = Require(8);
        long value = BinaryPrimitives.ReadInt64BigEndian(Bytes.Span.Slice(start, 8));

        Trace("int64", start, value);
        return value;
    }

    // ByteBuffer.getFloat()
    public float ReadSingle()
    {
        int start = Require(4);
        float value = BinaryPrimitives.ReadSingleBigEndian(Bytes.Span.Slice(start, 4));

        Trace("float32", start, value);
        return value;
    }

    // ByteBuffer.getDouble()
    public double ReadDouble()
    {
        int start = Require(8);
        double value = BinaryPrimitives.ReadDoubleBigEndian(Bytes.Span.Slice(start, 8));

        Trace("float64", start, value);
        return value;
    }

    // ByteBuffer.getChar()
    public char ReadChar()
    {
        int start = Require(2);
        char value = (char)BinaryPrimitives.ReadUInt16BigEndian(Bytes.Span.Slice(start, 2));

        Trace("char", start, value);
        return value;
    }

    // GameWindow.ReadString(ByteBuffer)
    // int16 byte-length followed by UTF-8 bytes
    public string ReadString()
    {
        int start = Position;
        bool previousSuppression = _suppressTrace;
        string value;

        try
        {
            _suppressTrace = true;

            short numBytes = ReadInt16();

            value = numBytes <= 0
                ? string.Empty
                : Encoding.UTF8.GetString(ReadBytes(numBytes).Span);
        }
        finally
        {
            _suppressTrace = previousSuppression;
        }

        Trace("string", start, value);
        return value;
    }

    public ReadOnlyMemory<byte> ReadBytes(int count)
    {
        int start = Require(count);
        ReadOnlyMemory<byte> value = Bytes.Slice(start, count);

        Trace("bytes", start, $"{count} bytes");
        return value;
    }

    public PlayerBlobReader SetTracer(TraceCollector? tracer)
    {
        _tracer = tracer;
        return this;
    }

    public PlayerBlobReader Label(string name, string? source = null, string? condition = null)
    {
        _tracer?.Label(name, source, condition);
        return this;
    }

    public PlayerBlobReader BeginScope(string name, string? source = null, string? condition = null)
    {
        _tracer?.BeginScope(name, _position, source, condition);
        return this;
    }

    public PlayerBlobReader EndScope()
    {
        _tracer?.EndScope(_position);
        return this;
    }

    private void Trace(string type, int start, object? value)
    {
        if (!_suppressTrace)
        {
            _tracer?.Record(type, start, _position - start, value);
        }
    }

    public TraceNode? FinishTrace()
    {
        return _tracer?.Finish(_position);
    }
}

public sealed class BinaryReadException(string message, int offset) : Exception(message)
{
    public int Offset { get; } = offset;
}