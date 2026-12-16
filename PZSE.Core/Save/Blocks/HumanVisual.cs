using PZSE.Core.Binary;

namespace PZSE.Core.Save.Blocks;

public readonly record struct RgbColor(byte R, byte G, byte B);

public sealed class ItemVisualData
{
    public byte Flags { get; set; }
    public string FullType { get; set; } = string.Empty;
    public string AlternateModelName { get; set; } = string.Empty;
    public string ClothingItemName { get; set; } = string.Empty;
    public RgbColor? Tint { get; set; }
    public sbyte? BaseTexture { get; set; }
    public sbyte? TextureChoice { get; set; }
    public float? Hue { get; set; }
    public string? Decal { get; set; }
    public List<sbyte> Blood { get; } = [];
    public List<sbyte> Dirt { get; } = [];
    public List<sbyte> Holes { get; } = [];
    public List<sbyte> BasicPatches { get; } = [];
    public List<sbyte> DenimPatches { get; } = [];
    public List<sbyte> LeatherPatches { get; } = [];

    private const byte FlagTint = 0x01;
    private const byte FlagBaseTexture = 0x02;
    private const byte FlagTextureChoice = 0x04;
    private const byte FlagHue = 0x08;
    private const byte FlagDecal = 0x10;

    public static ItemVisualData Read(PlayerBlobReader reader)
    {
        byte flags = reader.ReadUInt8();
        var data = new ItemVisualData
        {
            Flags = flags,
            FullType = reader.ReadString(),
            AlternateModelName = reader.ReadString(),
            ClothingItemName = reader.ReadString(),
            Tint = (flags & FlagTint) != 0 ? HumanVisualData.ReadColor(reader) : null,
            BaseTexture = (flags & FlagBaseTexture) != 0 ? reader.ReadInt8() : null,
            TextureChoice = (flags & FlagTextureChoice) != 0 ? reader.ReadInt8() : null,
            Hue = (flags & FlagHue) != 0 ? reader.ReadSingle() : null,
            Decal = (flags & FlagDecal) != 0 ? reader.ReadString() : null
        };

        HumanVisualData.ReadByteArray(reader, data.Blood);
        HumanVisualData.ReadByteArray(reader, data.Dirt);
        HumanVisualData.ReadByteArray(reader, data.Holes);
        HumanVisualData.ReadByteArray(reader, data.BasicPatches);
        HumanVisualData.ReadByteArray(reader, data.DenimPatches);
        HumanVisualData.ReadByteArray(reader, data.LeatherPatches);
        return data;
    }

    public static void Write(PlayerBlobWriter writer, ItemVisualData data)
    {
        writer.WriteUInt8(data.Flags);
        writer.WriteString(data.FullType);
        writer.WriteString(data.AlternateModelName);
        writer.WriteString(data.ClothingItemName);
        if ((data.Flags & FlagTint) != 0 && data.Tint is { } tint)
        {
            HumanVisualData.WriteColor(writer, tint);
        }
        if ((data.Flags & FlagBaseTexture) != 0)
        {
            writer.WriteInt8(data.BaseTexture ?? 0);
        }
        if ((data.Flags & FlagTextureChoice) != 0)
        {
            writer.WriteInt8(data.TextureChoice ?? 0);
        }
        if ((data.Flags & FlagHue) != 0)
        {
            writer.WriteSingle(data.Hue ?? 0f);
        }
        if ((data.Flags & FlagDecal) != 0)
        {
            writer.WriteString(data.Decal ?? string.Empty);
        }

        HumanVisualData.WriteByteArray(writer, data.Blood);
        HumanVisualData.WriteByteArray(writer, data.Dirt);
        HumanVisualData.WriteByteArray(writer, data.Holes);
        HumanVisualData.WriteByteArray(writer, data.BasicPatches);
        HumanVisualData.WriteByteArray(writer, data.DenimPatches);
        HumanVisualData.WriteByteArray(writer, data.LeatherPatches);
    }

    public bool ContentEquals(ItemVisualData other)
    {
        return Flags == other.Flags
            && FullType == other.FullType
            && AlternateModelName == other.AlternateModelName
            && ClothingItemName == other.ClothingItemName
            && Tint == other.Tint
            && BaseTexture == other.BaseTexture
            && TextureChoice == other.TextureChoice
            && Nullable.Equals(Hue, other.Hue)
            && Decal == other.Decal
            && Blood.SequenceEqual(other.Blood)
            && Dirt.SequenceEqual(other.Dirt)
            && Holes.SequenceEqual(other.Holes)
            && BasicPatches.SequenceEqual(other.BasicPatches)
            && DenimPatches.SequenceEqual(other.DenimPatches)
            && LeatherPatches.SequenceEqual(other.LeatherPatches);
    }
}

/// <summary>
/// <c>HumanVisual</c> and <c>ItemVisual</c> serialization — the character's appearance.
/// </summary>
public sealed class HumanVisualData
{
    private const byte HvBeardColor = 0x02;
    private const byte HvHairColor = 0x04;
    private const byte HvSkinColor = 0x08;
    private const byte HvBeardModel = 0x10;
    private const byte HvHairModel = 0x20;
    private const byte HvSkinTextureName = 0x40;

    private const byte HvNaturalBeardColor = 0x02;
    private const byte HvNaturalHairColor = 0x04;

    public byte Flags1 { get; set; }
    public RgbColor? HairColor { get; set; }
    public RgbColor? BeardColor { get; set; }
    public RgbColor? SkinColor { get; set; }
    public sbyte BodyHair { get; set; }
    public sbyte SkinTexture { get; set; }
    public sbyte ZombieRotStage { get; set; }
    public string? SkinTextureName { get; set; }
    public string? BeardModel { get; set; }
    public string? HairModel { get; set; }
    public List<sbyte> Blood { get; } = [];
    public List<sbyte> Dirt { get; } = [];
    public List<sbyte> Holes { get; } = [];
    public List<ItemVisualData> BodyVisuals { get; } = [];
    public string NonAttachedHair { get; set; } = string.Empty;
    public byte Flags2 { get; set; }
    public RgbColor? NaturalHairColor { get; set; }
    public RgbColor? NaturalBeardColor { get; set; }

    internal static RgbColor ReadColor(PlayerBlobReader reader)
        => new(reader.ReadUInt8(), reader.ReadUInt8(), reader.ReadUInt8());

    internal static void WriteColor(PlayerBlobWriter writer, RgbColor color)
    {
        writer.WriteUInt8(color.R);
        writer.WriteUInt8(color.G);
        writer.WriteUInt8(color.B);
    }

    internal static void ReadByteArray(PlayerBlobReader reader, List<sbyte> dest)
    {
        sbyte count = reader.ReadInt8();
        for (int i = 0; i < count; i++)
        {
            dest.Add(reader.ReadInt8());
        }
    }

    internal static void WriteByteArray(PlayerBlobWriter writer, List<sbyte> values)
    {
        writer.WriteInt8(checked((sbyte)values.Count));
        foreach (sbyte v in values)
        {
            writer.WriteInt8(v);
        }
    }

    public static HumanVisualData Read(PlayerBlobReader reader)
    {
        byte flags1 = reader.ReadUInt8();
        // Read order differs from flag-building order: hair, beard, skin.
        RgbColor? hairColor = (flags1 & HvHairColor) != 0 ? ReadColor(reader) : null;
        RgbColor? beardColor = (flags1 & HvBeardColor) != 0 ? ReadColor(reader) : null;
        RgbColor? skinColor = (flags1 & HvSkinColor) != 0 ? ReadColor(reader) : null;

        sbyte bodyHair = reader.ReadInt8();
        sbyte skinTexture = reader.ReadInt8();
        sbyte zombieRotStage = reader.ReadInt8();

        string? skinTextureName = (flags1 & HvSkinTextureName) != 0 ? reader.ReadString() : null;
        string? beardModel = (flags1 & HvBeardModel) != 0 ? reader.ReadString() : null;
        string? hairModel = (flags1 & HvHairModel) != 0 ? reader.ReadString() : null;

        var data = new HumanVisualData
        {
            Flags1 = flags1,
            HairColor = hairColor,
            BeardColor = beardColor,
            SkinColor = skinColor,
            BodyHair = bodyHair,
            SkinTexture = skinTexture,
            ZombieRotStage = zombieRotStage,
            SkinTextureName = skinTextureName,
            BeardModel = beardModel,
            HairModel = hairModel
        };

        ReadByteArray(reader, data.Blood);
        ReadByteArray(reader, data.Dirt);
        ReadByteArray(reader, data.Holes);

        sbyte visualCount = reader.ReadInt8();
        for (int i = 0; i < visualCount; i++)
        {
            data.BodyVisuals.Add(ItemVisualData.Read(reader));
        }

        data.NonAttachedHair = reader.ReadString();
        byte flags2 = reader.ReadUInt8();
        data.Flags2 = flags2;
        data.NaturalHairColor = (flags2 & HvNaturalHairColor) != 0 ? ReadColor(reader) : null;
        data.NaturalBeardColor = (flags2 & HvNaturalBeardColor) != 0 ? ReadColor(reader) : null;

        return data;
    }

    public static void Write(PlayerBlobWriter writer, HumanVisualData data)
    {
        writer.WriteUInt8(data.Flags1);
        if ((data.Flags1 & HvHairColor) != 0 && data.HairColor is { } hairColor) WriteColor(writer, hairColor);
        if ((data.Flags1 & HvBeardColor) != 0 && data.BeardColor is { } beardColor) WriteColor(writer, beardColor);
        if ((data.Flags1 & HvSkinColor) != 0 && data.SkinColor is { } skinColor) WriteColor(writer, skinColor);

        writer.WriteInt8(data.BodyHair);
        writer.WriteInt8(data.SkinTexture);
        writer.WriteInt8(data.ZombieRotStage);

        if ((data.Flags1 & HvSkinTextureName) != 0) writer.WriteString(data.SkinTextureName ?? string.Empty);
        if ((data.Flags1 & HvBeardModel) != 0) writer.WriteString(data.BeardModel ?? string.Empty);
        if ((data.Flags1 & HvHairModel) != 0) writer.WriteString(data.HairModel ?? string.Empty);

        WriteByteArray(writer, data.Blood);
        WriteByteArray(writer, data.Dirt);
        WriteByteArray(writer, data.Holes);

        writer.WriteInt8(checked((sbyte)data.BodyVisuals.Count));
        foreach (ItemVisualData visual in data.BodyVisuals)
        {
            ItemVisualData.Write(writer, visual);
        }

        writer.WriteString(data.NonAttachedHair);
        writer.WriteUInt8(data.Flags2);
        if ((data.Flags2 & HvNaturalHairColor) != 0 && data.NaturalHairColor is { } natHair) WriteColor(writer, natHair);
        if ((data.Flags2 & HvNaturalBeardColor) != 0 && data.NaturalBeardColor is { } natBeard) WriteColor(writer, natBeard);
    }

    public bool ContentEquals(HumanVisualData other)
    {
        return Flags1 == other.Flags1
            && HairColor == other.HairColor
            && BeardColor == other.BeardColor
            && SkinColor == other.SkinColor
            && BodyHair == other.BodyHair
            && SkinTexture == other.SkinTexture
            && ZombieRotStage == other.ZombieRotStage
            && SkinTextureName == other.SkinTextureName
            && BeardModel == other.BeardModel
            && HairModel == other.HairModel
            && Blood.SequenceEqual(other.Blood)
            && Dirt.SequenceEqual(other.Dirt)
            && Holes.SequenceEqual(other.Holes)
            && BodyVisuals.Count == other.BodyVisuals.Count
            && BodyVisuals.Zip(other.BodyVisuals, (a, b) => a.ContentEquals(b)).All(x => x)
            && NonAttachedHair == other.NonAttachedHair
            && Flags2 == other.Flags2
            && NaturalHairColor == other.NaturalHairColor
            && NaturalBeardColor == other.NaturalBeardColor;
    }
}
