using PZSE.Core.Binary;

namespace PZSE.Core.Save.Blocks;

public sealed class XpBoostEntry
{
    public string Perk { get; set; } = string.Empty;
    public int Level { get; set; }
}

/// <summary>
/// <c>SurvivorDesc</c> serialization — the character's identity block.
/// Mirrors <c>SurvivorDesc.save</c> / <c>SurvivorDesc.load</c>.
/// </summary>
public sealed class SurvivorDescData
{
    public int Id { get; set; }
    public string Forename { get; set; } = string.Empty;
    public string Surname { get; set; } = string.Empty;
    public string Torso { get; set; } = string.Empty;
    public bool Female { get; set; }
    public string Profession { get; set; } = string.Empty;
    public List<string> Extra { get; } = [];
    public List<XpBoostEntry> XpBoosts { get; } = [];
    public string? VoicePrefix { get; set; }
    public float? VoicePitch { get; set; }
    public int? VoiceType { get; set; }

    public static SurvivorDescData Read(PlayerBlobReader reader, int worldVersion)
    {
        var data = new SurvivorDescData
        {
            Id = reader.ReadInt32(),
            Forename = reader.ReadString(),
            Surname = reader.ReadString(),
            Torso = reader.ReadString(),
            Female = reader.ReadInt32() == 1,
            Profession = reader.ReadString()
        };

        if (reader.ReadInt32() == 1)
        {
            int size = reader.ReadInt32();
            for (int i = 0; i < size; i++)
            {
                data.Extra.Add(reader.ReadString());
            }
        }

        int boostCount = reader.ReadInt32();
        for (int i = 0; i < boostCount; i++)
        {
            data.XpBoosts.Add(new XpBoostEntry
            {
                Perk = reader.ReadString(),
                Level = reader.ReadInt32()
            });
        }

        if (worldVersion >= SaveVersion.Gates.SurvivorDescVoice)
        {
            data.VoicePrefix = reader.ReadString();
            data.VoicePitch = reader.ReadSingle();
            data.VoiceType = reader.ReadInt32();
        }

        return data;
    }

    public static void Write(PlayerBlobWriter writer, SurvivorDescData data, int worldVersion)
    {
        const string src = "SurvivorDesc.save / characters/SurvivorDesc.java";
        writer.Label("id", src).WriteInt32(data.Id);
        writer.Label("forename", src).WriteString(data.Forename);
        writer.Label("surname", src).WriteString(data.Surname);
        writer.Label("torso", src).WriteString(data.Torso);
        writer.Label("female (1 = true)", src).WriteInt32(data.Female ? 1 : 0);
        writer.Label("profession", src).WriteString(data.Profession);

        if (data.Extra.Count > 0)
        {
            writer.Label("hasExtra", src).WriteInt32(1);
            writer.Label("extra.count", src).WriteInt32(data.Extra.Count);
            foreach (string value in data.Extra)
            {
                writer.Label("extra.item", src).WriteString(value);
            }
        }
        else
        {
            writer.Label("hasExtra", src).WriteInt32(0);
        }

        writer.Label("xpBoosts.count", src).WriteInt32(data.XpBoosts.Count);
        foreach (XpBoostEntry boost in data.XpBoosts)
        {
            writer.Label("xpBoost.perk", src).WriteString(boost.Perk);
            writer.Label("xpBoost.level", src).WriteInt32(boost.Level);
        }

        if (worldVersion >= SaveVersion.Gates.SurvivorDescVoice)
        {
            string cond = $"worldVersion >= {SaveVersion.Gates.SurvivorDescVoice}";
            writer.Label("voicePrefix", src, cond).WriteString(data.VoicePrefix ?? string.Empty);
            writer.Label("voicePitch", src, cond).WriteSingle(data.VoicePitch ?? 0f);
            writer.Label("voiceType", src, cond).WriteInt32(data.VoiceType ?? 0);
        }
    }
}
