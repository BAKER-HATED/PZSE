using PZSE.Core.Binary;

namespace PZSE.Core.Save;

public static class LuaTypes
{
    public const sbyte String = 0;
    public const sbyte Double = 1;
    public const sbyte Table = 2;
    public const sbyte Boolean = 3;
}

public sealed class LuaEntry
{
    public sbyte KeyType { get; set; }
    public object Key { get; set; } = string.Empty;
    public sbyte ValueType { get; set; }
    public object Value { get; set; } = string.Empty;

    public LuaEntry Clone() => new()
    {
        KeyType = KeyType,
        Key = Key,
        ValueType = ValueType,
        Value = Value is LuaTable nested ? nested.Clone() : Value
    };

    public static bool EqualsValue(object? a, object? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null) return false;
        if (a is LuaTable ta && b is LuaTable tb) return ta.ContentEquals(tb);
        return Equals(a, b);
    }
}

public sealed class LuaTable
{
    public List<LuaEntry> Entries { get; } = [];

    public LuaTable Clone()
    {
        var copy = new LuaTable();
        foreach (LuaEntry entry in Entries)
        {
            copy.Entries.Add(entry.Clone());
        }
        return copy;
    }

    public bool ContentEquals(LuaTable? other)
    {
        if (other is null) return false;
        if (Entries.Count != other.Entries.Count) return false;
        for (int i = 0; i < Entries.Count; i++)
        {
            LuaEntry a = Entries[i];
            LuaEntry b = other.Entries[i];
            if (a.KeyType != b.KeyType || a.ValueType != b.ValueType) return false;
            if (!Equals(a.Key, b.Key)) return false;
            if (!LuaEntry.EqualsValue(a.Value, b.Value)) return false;
        }
        return true;
    }

    public static LuaTable Read(PlayerBlobReader reader)
    {
        int count = reader.ReadInt32();
        if (count < 0)
        {
            throw new InvalidDataException($"Invalid lua table entry count {count}");
        }

        var table = new LuaTable();
        for (int i = 0; i < count; i++)
        {
            sbyte keyType = reader.ReadInt8();
            object key = ReadValue(reader, keyType);
            if (key is not string and not double)
            {
                throw new InvalidDataException($"Invalid lua table key type {keyType}");
            }

            sbyte valueType = reader.ReadInt8();
            object value = ReadValue(reader, valueType);
            table.Entries.Add(new LuaEntry
            {
                KeyType = keyType,
                Key = key,
                ValueType = valueType,
                Value = value
            });
        }

        return table;
    }

    private static object ReadValue(PlayerBlobReader reader, sbyte type) => type switch
    {
        LuaTypes.String => reader.ReadString(),
        LuaTypes.Double => reader.ReadDouble(),
        LuaTypes.Boolean => reader.ReadBoolean(),
        LuaTypes.Table => Read(reader),
        _ => throw new InvalidDataException($"Invalid lua table type {type}")
    };

    public static void Write(PlayerBlobWriter writer, LuaTable table)
    {
        writer.WriteInt32(table.Entries.Count);
        foreach (LuaEntry entry in table.Entries)
        {
            writer.WriteInt8(entry.KeyType);
            WriteValue(writer, entry.KeyType, entry.Key);
            writer.WriteInt8(entry.ValueType);
            WriteValue(writer, entry.ValueType, entry.Value);
        }
    }

    private static void WriteValue(PlayerBlobWriter writer, sbyte type, object value)
    {
        switch (type)
        {
            case LuaTypes.String:
                writer.WriteString((string)value);
                break;
            case LuaTypes.Double:
                writer.WriteDouble(Convert.ToDouble(value));
                break;
            case LuaTypes.Boolean:
                writer.WriteBoolean((bool)value);
                break;
            case LuaTypes.Table:
                Write(writer, (LuaTable)value);
                break;
            default:
                throw new InvalidDataException($"Invalid lua table type {type}");
        }
    }

    public Dictionary<string, object?> ToPlainDictionary()
    {
        var result = new Dictionary<string, object?>();
        foreach (LuaEntry entry in Entries)
        {
            string key = Convert.ToString(entry.Key) ?? string.Empty;
            result[key] = entry.ValueType == LuaTypes.Table && entry.Value is LuaTable nested
                ? nested.ToPlainDictionary()
                : entry.Value;
        }
        return result;
    }
}
