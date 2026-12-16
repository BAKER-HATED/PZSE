using PZSE.Core.Binary;

namespace PZSE.Core.Save.Blocks;

public sealed class NutritionData
{
    public float Calories { get; set; }
    public float Proteins { get; set; }
    public float Lipids { get; set; }
    public float Carbohydrates { get; set; }
    public float Weight { get; set; }

    public static NutritionData Read(PlayerBlobReader reader) => new()
    {
        Calories = reader.ReadSingle(),
        Proteins = reader.ReadSingle(),
        Lipids = reader.ReadSingle(),
        Carbohydrates = reader.ReadSingle(),
        Weight = reader.ReadSingle()
    };

    public static void Write(PlayerBlobWriter writer, NutritionData data)
    {
        const string src = "Nutrition.save / characters/BodyDamage/Nutrition.java";
        writer.Label("calories", src).WriteSingle(data.Calories);
        writer.Label("proteins", src).WriteSingle(data.Proteins);
        writer.Label("lipids", src).WriteSingle(data.Lipids);
        writer.Label("carbohydrates", src).WriteSingle(data.Carbohydrates);
        writer.Label("weight", src).WriteSingle(data.Weight);
    }
}

public sealed record StringFloatEntry(string Key, float Value);
public sealed record StringIntEntry(string Key, int Value);
public sealed record StringLongEntry(string Key, long Value);

public sealed class FitnessData
{
    public List<StringFloatEntry> StiffnessInc { get; } = [];
    public List<StringIntEntry> StiffnessTimer { get; } = [];
    public List<StringFloatEntry> Regularity { get; } = [];
    public List<string> BodypartToIncStiffness { get; } = [];
    public List<StringLongEntry> ExeTimer { get; } = [];

    public static FitnessData Read(PlayerBlobReader reader)
    {
        var data = new FitnessData();

        int size = reader.ReadInt32();
        for (int i = 0; i < size; i++)
            data.StiffnessInc.Add(new StringFloatEntry(reader.ReadString(), reader.ReadSingle()));

        size = reader.ReadInt32();
        for (int i = 0; i < size; i++)
            data.StiffnessTimer.Add(new StringIntEntry(reader.ReadString(), reader.ReadInt32()));

        size = reader.ReadInt32();
        for (int i = 0; i < size; i++)
            data.Regularity.Add(new StringFloatEntry(reader.ReadString(), reader.ReadSingle()));

        size = reader.ReadInt32();
        for (int i = 0; i < size; i++)
            data.BodypartToIncStiffness.Add(reader.ReadString());

        size = reader.ReadInt32();
        for (int i = 0; i < size; i++)
            data.ExeTimer.Add(new StringLongEntry(reader.ReadString(), reader.ReadInt64()));

        return data;
    }

    public static void Write(PlayerBlobWriter writer, FitnessData data)
    {
        writer.WriteInt32(data.StiffnessInc.Count);
        foreach (StringFloatEntry e in data.StiffnessInc)
        {
            writer.WriteString(e.Key);
            writer.WriteSingle(e.Value);
        }

        writer.WriteInt32(data.StiffnessTimer.Count);
        foreach (StringIntEntry e in data.StiffnessTimer)
        {
            writer.WriteString(e.Key);
            writer.WriteInt32(e.Value);
        }

        writer.WriteInt32(data.Regularity.Count);
        foreach (StringFloatEntry e in data.Regularity)
        {
            writer.WriteString(e.Key);
            writer.WriteSingle(e.Value);
        }

        writer.WriteInt32(data.BodypartToIncStiffness.Count);
        foreach (string e in data.BodypartToIncStiffness)
        {
            writer.WriteString(e);
        }

        writer.WriteInt32(data.ExeTimer.Count);
        foreach (StringLongEntry e in data.ExeTimer)
        {
            writer.WriteString(e.Key);
            writer.WriteInt64(e.Value);
        }
    }
}

public sealed class CraftHistoryEntry
{
    public string Key { get; set; } = string.Empty;
    public int CraftCount { get; set; }
    public double LastCraftTime { get; set; }
}

public sealed class CraftHistoryData
{
    public List<CraftHistoryEntry> Entries { get; } = [];

    public static CraftHistoryData Read(PlayerBlobReader reader)
    {
        int count = reader.ReadInt32();
        var data = new CraftHistoryData();
        for (int i = 0; i < count; i++)
        {
            int keyCharCount = reader.ReadInt32();
            string key = reader.ReadUtf16String(keyCharCount);
            int craftCount = reader.ReadInt32();
            double lastCraftTime = reader.ReadDouble();
            data.Entries.Add(new CraftHistoryEntry
            {
                Key = key,
                CraftCount = craftCount,
                LastCraftTime = lastCraftTime
            });
        }
        return data;
    }

    public static void Write(PlayerBlobWriter writer, CraftHistoryData data)
    {
        writer.WriteInt32(data.Entries.Count);
        foreach (CraftHistoryEntry entry in data.Entries)
        {
            writer.WriteInt32(entry.Key.Length);
            writer.WriteUtf16String(entry.Key);
            writer.WriteInt32(entry.CraftCount);
            writer.WriteDouble(entry.LastCraftTime);
        }
    }
}

public sealed class PlayerCheatsData
{
    public List<sbyte> Cheats { get; } = [];

    public static PlayerCheatsData Read(PlayerBlobReader reader)
    {
        int size = reader.ReadInt32();
        var data = new PlayerCheatsData();
        for (int i = 0; i < size; i++)
        {
            data.Cheats.Add(reader.ReadInt8());
        }
        return data;
    }

    public static void Write(PlayerBlobWriter writer, PlayerCheatsData data)
    {
        const string src = "PlayerCheats.save / characters/PlayerCheats.java";
        writer.Label("count", src).WriteInt32(data.Cheats.Count);
        foreach (sbyte cheat in data.Cheats)
        {
            writer.Label("cheat", src).WriteInt8(cheat);
        }
    }
}
