using System.Buffers.Binary;
using System.Text;
using PZSE.Core.Trace;

namespace PZSE.Core.Binary;

/// <summary>
/// Big-endian binary reader that mirrors the semantics of <c>java.nio.ByteBuffer</c>
/// as used throughout Project Zomboid's save code.
/// </summary>
public sealed class PlayerBlobReader
{
    private TraceCollector? _tracer;
    private bool _suppressTrace;

    public PlayerBlobReader(ReadOnlyMemory<byte> bytes, int position = 0)
    {
        Bytes = bytes;
        Position = position;
    }

    public ReadOnlyMemory<byte> Bytes { get; }

    public int Position
    {
        get;
        set
        {
            if (value < 0 || value > Bytes.Length)
            {
                throw new BinaryReadException($"Position {value} out of bounds", field);
            }

            field = value;
        }
    }

    public int Length => Bytes.Length;
    
    public int Remaining => Bytes.Length - Position;

    public bool EndOfStream => Position >= Bytes.Length;

    #region Read Methods

    public sbyte ReadInt8()
    {
        int start = Require(1);
        sbyte value = unchecked((sbyte)Bytes.Span[start]); // Java byte is signed [-128..127]. But C# byte is [0..255]. Must be converted.
        Trace("int8", start, value);
        return value;
    }

    public byte ReadUInt8()
    {
        int start = Require(1);
        byte value = Bytes.Span[start];
        Trace("uint8", start, value);
        return value;
    }

    public bool ReadBoolean()
    {
        int start = Require(1);
        bool value = unchecked((sbyte)Bytes.Span[start]) != 0;
        Trace("boolean", start, value);
        return value;
    }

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

    public long ReadInt64()
    {
        int start = Require(8);
        long value = BinaryPrimitives.ReadInt64BigEndian(Bytes.Span.Slice(start, 8));
        Trace("int64", start, value);
        return value;
    }

    public float ReadSingle()
    {
        int start = Require(4);
        float value = BinaryPrimitives.ReadSingleBigEndian(Bytes.Span.Slice(start, 4));
        Trace("float32", start, value);
        return value;
    }

    public double ReadDouble()
    {
        int start = Require(8);
        double value = BinaryPrimitives.ReadDoubleBigEndian(Bytes.Span.Slice(start, 8));
        Trace("float64", start, value);
        return value;
    }

    public char ReadChar()
    {
        int start = Require(2);
        char value = (char)BinaryPrimitives.ReadUInt16BigEndian(Bytes.Span.Slice(start, 2));
        Trace("char", start, value);
        return value;
    }

    /// <summary>
    /// Mirrors <c>GameWindow.ReadString(ByteBuffer)</c>: int16 byte-length followed by UTF-8 bytes.
    /// </summary>
    public string ReadString()
    {
        int start = Position;
        bool previousSuppression = _suppressTrace;
        string value;

        try
        {
            _suppressTrace = true;
            short numBytes = ReadInt16();
            value = numBytes <= 0 ? string.Empty : Encoding.UTF8.GetString(Bytes.Span.Slice(Require(numBytes), numBytes));
        }
        finally
        {
            _suppressTrace = previousSuppression;
        }

        Trace("string", start, value);
        return value;
    }

    /// <summary>
    /// Reads <paramref name="count"/> UTF-16 code units written with <c>ByteBuffer.putChar</c>.
    /// Used by <c>PlayerCraftHistory.save/load</c>.
    /// </summary>
    public string ReadUtf16String(int count)
    {
        if (count < 0)
        {
            throw new BinaryReadException($"Negative UTF-16 string count {count}", Position);
        }

        int start = Position;
        bool previousSuppression = _suppressTrace;
        string value;

        try
        {
            _suppressTrace = true;
            if (count == 0)
            {
                value = string.Empty;
            }
            else
            {
                char[] chars = new char[count];
                for (int i = 0; i < count; i++)
                {
                    chars[i] = ReadChar();
                }

                value = new string(chars);
            }
        }
        finally
        {
            _suppressTrace = previousSuppression;
        }

        Trace("utf16String", start, value);
        return value;
    }

    public byte[] ReadBytes(int count)
    {
        int start = Require(count);
        byte[] value = Bytes.Span.Slice(start, count).ToArray();
        Trace("bytes", start, $"{count} bytes");
        return value;
    }

    #endregion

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
        _tracer?.BeginScope(name, Position, source, condition);
        return this;
    }

    public PlayerBlobReader EndScope()
    {
        _tracer?.EndScope(Position);
        return this;
    }

    public TraceNode? FinishTrace() => _tracer?.Finish(Position);

    private int Require(int count)
    {
        if (count < 0 || count > Remaining)
        {
            throw new BinaryReadException($"Unexpected end of buffer: needed {count} byte(s) at offset {Position}, only {Remaining} remaining", Position);
        }

        int start = Position;
        Position += count;
        return start;
    }

    private void Trace(string type, int start, object? value)
    {
        if (!_suppressTrace)
        {
            _tracer?.Record(type, start, Position - start, value);
        }
    }
}

public sealed class BinaryReadException(string message, int offset) : Exception(message)
{
    public int Offset { get; } = offset;
}
