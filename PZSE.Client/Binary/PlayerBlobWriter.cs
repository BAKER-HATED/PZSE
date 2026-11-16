using System.Buffers.Binary;
using System.Text;

namespace PZSE.Client.Binary;

public sealed class PlayerBlobWriter
{
    private byte[] _buffer;
    private int _position;

    public int Position => _position;

    public PlayerBlobWriter(int initialCapacity = 64 * 1024)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(initialCapacity);
        _buffer = new byte[initialCapacity];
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

    // ByteBuffer.put(byte)
    public PlayerBlobWriter WriteInt8(sbyte value)
    {
        int start = Ensure(1);
        _buffer[start] = unchecked((byte)value);
        return this;
    }

    // output.put((byte)(flag ? 1 : 0))
    public PlayerBlobWriter WriteBoolean(bool value)
    {
        return WriteInt8(value ? (sbyte)1 : (sbyte)0);
    }

    // ByteBuffer.putShort(short)
    public PlayerBlobWriter WriteInt16(short value)
    {
        int start = Ensure(2);
        BinaryPrimitives.WriteInt16BigEndian(_buffer.AsSpan(start, 2), value);
        return this;
    }

    // ByteBuffer.putInt(int)
    public PlayerBlobWriter WriteInt32(int value)
    {
        int start = Ensure(4);
        BinaryPrimitives.WriteInt32BigEndian(_buffer.AsSpan(start, 4), value);
        return this;
    }

    // ByteBuffer.putLong(long)
    public PlayerBlobWriter WriteInt64(long value)
    {
        int start = Ensure(8);
        BinaryPrimitives.WriteInt64BigEndian(_buffer.AsSpan(start, 8), value);
        return this;
    }

    // ByteBuffer.putFloat(float)
    public PlayerBlobWriter WriteSingle(float value)
    {
        int start = Ensure(4);
        BinaryPrimitives.WriteSingleBigEndian(_buffer.AsSpan(start, 4), value);
        return this;
    }

    // ByteBuffer.putDouble(double)
    public PlayerBlobWriter WriteDouble(double value)
    {
        int start = Ensure(8);
        BinaryPrimitives.WriteDoubleBigEndian(_buffer.AsSpan(start, 8), value);
        return this;
    }

    // ByteBuffer.putChar(char)
    public PlayerBlobWriter WriteChar(char value)
    {
        int start = Ensure(2);
        BinaryPrimitives.WriteUInt16BigEndian(_buffer.AsSpan(start, 2), value);
        return this;
    }

    public PlayerBlobWriter WriteBytes(ReadOnlySpan<byte> value)
    {
        int start = Ensure(value.Length);
        value.CopyTo(_buffer.AsSpan(start, value.Length));
        return this;
    }

    // GameWindow.WriteString(ByteBuffer, String)
    public PlayerBlobWriter WriteString(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return WriteInt16(0);
        }

        byte[] encoded = Encoding.UTF8.GetBytes(value);

        if (encoded.Length > short.MaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(value), "Encoded string is too long.");
        }

        WriteInt16((short)encoded.Length);
        WriteBytes(encoded);

        return this;
    }

    // Writes UTF-16 code units without a length prefix.
    public PlayerBlobWriter WriteUtf16String(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        foreach (char c in value)
        {
            WriteChar(c);
        }

        return this;
    }

    public byte[] ToArray()
    {
        return _buffer.AsSpan(0, _position).ToArray();
    }
}