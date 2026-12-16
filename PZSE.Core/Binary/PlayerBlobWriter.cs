using System.Buffers.Binary;
using System.Text;
using PZSE.Core.Trace;

namespace PZSE.Core.Binary;

/// <summary>
/// Big-endian binary writer that mirrors <c>java.nio.ByteBuffer</c> writes used by Project Zomboid's save code.
/// </summary>
public sealed class PlayerBlobWriter
{
    private byte[] _buffer;
    private int _position;
    private TraceCollector? _tracer;
    private bool _suppressTrace;

    public int Position => _position;

    public PlayerBlobWriter(int initialCapacity = 64 * 1024)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(initialCapacity);
        _buffer = new byte[initialCapacity];
    }

    public PlayerBlobWriter SetTracer(TraceCollector? tracer)
    {
        _tracer = tracer;
        return this;
    }

    public PlayerBlobWriter Label(string name, string? source = null, string? condition = null)
    {
        _tracer?.Label(name, source, condition);
        return this;
    }

    public PlayerBlobWriter BeginScope(string name, string? source = null, string? condition = null)
    {
        _tracer?.BeginScope(name, _position, source, condition);
        return this;
    }

    public PlayerBlobWriter EndScope()
    {
        _tracer?.EndScope(_position);
        return this;
    }

    private int Ensure(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);

        int required = checked(_position + count);
        if (required > _buffer.Length)
        {
            int capacity = _buffer.Length == 0 ? 1024 : _buffer.Length;
            while (capacity < required)
            {
                capacity = checked(capacity * 2);
            }

            Array.Resize(ref _buffer, capacity);
        }

        int start = _position;
        _position = required;
        return start;
    }

    public PlayerBlobWriter WriteInt8(sbyte value)
    {
        int start = Ensure(1);
        _buffer[start] = unchecked((byte)value);
        Trace("int8", start, value);
        return this;
    }

    public PlayerBlobWriter WriteUInt8(byte value)
    {
        int start = Ensure(1);
        _buffer[start] = value;
        Trace("uint8", start, value);
        return this;
    }

    public PlayerBlobWriter WriteBoolean(bool value)
    {
        int start = Ensure(1);
        _buffer[start] = value ? (byte)1 : (byte)0;
        Trace("boolean", start, value);
        return this;
    }

    public PlayerBlobWriter WriteInt16(short value)
    {
        int start = Ensure(2);
        BinaryPrimitives.WriteInt16BigEndian(_buffer.AsSpan(start, 2), value);
        Trace("int16", start, value);
        return this;
    }

    public PlayerBlobWriter WriteInt32(int value)
    {
        int start = Ensure(4);
        BinaryPrimitives.WriteInt32BigEndian(_buffer.AsSpan(start, 4), value);
        Trace("int32", start, value);
        return this;
    }

    public PlayerBlobWriter WriteInt64(long value)
    {
        int start = Ensure(8);
        BinaryPrimitives.WriteInt64BigEndian(_buffer.AsSpan(start, 8), value);
        Trace("int64", start, value);
        return this;
    }

    public PlayerBlobWriter WriteSingle(float value)
    {
        int start = Ensure(4);
        BinaryPrimitives.WriteSingleBigEndian(_buffer.AsSpan(start, 4), value);
        Trace("float32", start, value);
        return this;
    }

    public PlayerBlobWriter WriteDouble(double value)
    {
        int start = Ensure(8);
        BinaryPrimitives.WriteDoubleBigEndian(_buffer.AsSpan(start, 8), value);
        Trace("float64", start, value);
        return this;
    }

    public PlayerBlobWriter WriteChar(char value)
    {
        int start = Ensure(2);
        BinaryPrimitives.WriteUInt16BigEndian(_buffer.AsSpan(start, 2), value);
        Trace("char", start, value);
        return this;
    }

    public PlayerBlobWriter WriteBytes(ReadOnlySpan<byte> value)
    {
        int start = Ensure(value.Length);
        value.CopyTo(_buffer.AsSpan(start, value.Length));
        Trace("bytes", start, $"{value.Length} bytes");
        return this;
    }

    public PlayerBlobWriter WriteString(string? value)
    {
        int start = _position;
        bool previousSuppression = _suppressTrace;

        try
        {
            _suppressTrace = true;

            if (string.IsNullOrEmpty(value))
            {
                WriteInt16(0);
            }
            else
            {
                byte[] encoded = Encoding.UTF8.GetBytes(value);
                if (encoded.Length > short.MaxValue)
                {
                    throw new ArgumentOutOfRangeException(nameof(value), "Encoded string is too long.");
                }

                WriteInt16((short)encoded.Length);
                WriteBytes(encoded);
            }
        }
        finally
        {
            _suppressTrace = previousSuppression;
        }

        Trace("string", start, value ?? string.Empty);
        return this;
    }

    public PlayerBlobWriter WriteUtf16String(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        int start = _position;
        bool previousSuppression = _suppressTrace;

        try
        {
            _suppressTrace = true;
            foreach (char c in value)
            {
                WriteChar(c);
            }
        }
        finally
        {
            _suppressTrace = previousSuppression;
        }

        Trace("utf16String", start, value);
        return this;
    }

    public byte[] ToArray() => _buffer.AsSpan(0, _position).ToArray();

    private void Trace(string type, int start, object? value)
    {
        if (!_suppressTrace)
        {
            _tracer?.Record(type, start, _position - start, value);
        }
    }
}
