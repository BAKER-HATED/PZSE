using PZSE.Core.Binary;

namespace PZSE.Core.Save.Blocks;

public sealed class CharacterTraitsData
{
    public List<string> Traits { get; } = [];

    public static CharacterTraitsData Read(PlayerBlobReader reader)
    {
        int count = reader.ReadInt32();
        var data = new CharacterTraitsData();
        for (int i = 0; i < count; i++)
        {
            data.Traits.Add(reader.ReadString());
        }
        return data;
    }

    public static void Write(PlayerBlobWriter writer, CharacterTraitsData data)
    {
        const string src = "CharacterTraits.save";
        writer.Label("count", src).WriteInt32(data.Traits.Count);
        foreach (string trait in data.Traits)
        {
            writer.Label("trait", src).WriteString(trait);
        }
    }
}

public sealed class PerkXpEntry
{
    public string Perk { get; set; } = string.Empty;
    public float Xp { get; set; }
}

public sealed class PerkLevelEntry
{
    public string Perk { get; set; } = string.Empty;
    public int Level { get; set; }
}

public sealed class PerkMultiplierEntry
{
    public string Perk { get; set; } = string.Empty;
    public float Multiplier { get; set; }
    public sbyte MinLevel { get; set; }
    public sbyte MaxLevel { get; set; }
}

/// <summary>
/// <c>IsoGameCharacter.XP</c> serialization, which also carries character traits.
/// </summary>
public sealed class XpData
{
    public CharacterTraitsData Traits { get; set; } = new();
    public float TotalXp { get; set; }
    public int Level { get; set; }
    public int LastLevel { get; set; }
    public List<PerkXpEntry> XpMap { get; } = [];
    public List<PerkLevelEntry> PerkLevels { get; } = [];
    public List<PerkMultiplierEntry> XpMultipliers { get; } = [];

    public static XpData Read(PlayerBlobReader reader)
    {
        var data = new XpData
        {
            Traits = CharacterTraitsData.Read(reader),
            TotalXp = reader.ReadSingle(),
            Level = reader.ReadInt32(),
            LastLevel = reader.ReadInt32()
        };

        int xpMapSize = reader.ReadInt32();
        for (int i = 0; i < xpMapSize; i++)
        {
            data.XpMap.Add(new PerkXpEntry
            {
                Perk = reader.ReadString(),
                Xp = reader.ReadSingle()
            });
        }

        int perkListSize = reader.ReadInt32();
        for (int i = 0; i < perkListSize; i++)
        {
            data.PerkLevels.Add(new PerkLevelEntry
            {
                Perk = reader.ReadString(),
                Level = reader.ReadInt32()
            });
        }

        int multiplierSize = reader.ReadInt32();
        for (int i = 0; i < multiplierSize; i++)
        {
            data.XpMultipliers.Add(new PerkMultiplierEntry
            {
                Perk = reader.ReadString(),
                Multiplier = reader.ReadSingle(),
                MinLevel = reader.ReadInt8(),
                MaxLevel = reader.ReadInt8()
            });
        }

        return data;
    }

    public static void Write(PlayerBlobWriter writer, XpData data)
    {
        const string src = "XP.save / characters/IsoGameCharacter.java:18349";
        writer.BeginScope("traits", "CharacterTraits.save");
        CharacterTraitsData.Write(writer, data.Traits);
        writer.EndScope();

        writer.Label("totalXp", src).WriteSingle(data.TotalXp);
        writer.Label("level", src).WriteInt32(data.Level);
        writer.Label("lastLevel", src).WriteInt32(data.LastLevel);

        writer.Label("xpMap.count", src).WriteInt32(data.XpMap.Count);
        foreach (PerkXpEntry entry in data.XpMap)
        {
            writer.Label("xpMap.perk", src).WriteString(entry.Perk);
            writer.Label("xpMap.xp", src).WriteSingle(entry.Xp);
        }

        writer.Label("perkLevels.count", src).WriteInt32(data.PerkLevels.Count);
        foreach (PerkLevelEntry entry in data.PerkLevels)
        {
            writer.Label("perkLevels.perk", src).WriteString(entry.Perk);
            writer.Label("perkLevels.level", src).WriteInt32(entry.Level);
        }

        writer.Label("xpMultipliers.count", src).WriteInt32(data.XpMultipliers.Count);
        foreach (PerkMultiplierEntry entry in data.XpMultipliers)
        {
            writer.Label("xpMultipliers.perk", src).WriteString(entry.Perk);
            writer.Label("xpMultipliers.multiplier", src).WriteSingle(entry.Multiplier);
            writer.Label("xpMultipliers.minLevel", src).WriteInt8(entry.MinLevel);
            writer.Label("xpMultipliers.maxLevel", src).WriteInt8(entry.MaxLevel);
        }
    }
}
