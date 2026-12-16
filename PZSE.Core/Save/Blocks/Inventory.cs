using PZSE.Core.Binary;

namespace PZSE.Core.Save.Blocks;

public sealed class InventoryItemData
{
    public int DataLength { get; set; }
    public short RegistryId { get; set; }
    public sbyte SaveType { get; set; }
    public int Id { get; set; }
    public byte[] Body { get; set; } = [];
}

public sealed class ItemGroupData
{
    public int Identical { get; set; }
    public required InventoryItemData Item { get; set; }
    public List<int> DuplicateIds { get; } = [];
}

public sealed class ItemHeaderInfo
{
    public bool Ok { get; set; }
    public int CurrentUses { get; set; } = 1;
    public sbyte? Condition { get; set; }
    public float? ItemCapacity { get; set; }
    public bool Activated { get; set; }
    public short HaveBeenRepaired { get; set; }
    public string? CustomName { get; set; }
    public byte HeaderFlags { get; set; }
    public int ExtendedFlags { get; set; }
}

/// <summary>
/// <c>ItemContainer</c> / <c>CompressIdenticalItems</c> / <c>InventoryItem</c> serialization.
/// Item bodies after the 7-byte prefix are preserved verbatim as opaque byte slices.
/// </summary>
public sealed class ItemContainerData
{
    private const int ItemPrefixBytes = 2 + 1 + 4;

    private const byte ItemFlagCurrentUses = 1;
    private const byte ItemFlagLegacy = 2;
    private const byte ItemFlagCondition = 4;
    private const byte ItemFlagVisual = 8;
    private const byte ItemFlagCustomColor = 16;
    private const byte ItemFlagItemCapacity = 32;
    private const byte ItemFlagExtended = 64;

    private const int ItemExtModData = 1;
    private const int ItemExtActivated = 2;
    private const int ItemExtRepaired = 4;
    private const int ItemExtCustomNameString = 8;

    public string Type { get; set; } = string.Empty;
    public bool Explored { get; set; }
    public List<ItemGroupData> Groups { get; } = [];
    public bool HasBeenLooted { get; set; }
    public int Capacity { get; set; }

    private static InventoryItemData ReadItem(PlayerBlobReader reader)
    {
        int dataLength = reader.ReadInt32();
        if (dataLength <= 0)
        {
            throw new InvalidDataException($"Invalid item data length {dataLength} at offset {reader.Position - 4}");
        }
        if (dataLength < ItemPrefixBytes)
        {
            throw new InvalidDataException($"Item data length {dataLength} is too small to contain an item header");
        }

        short registryId = reader.ReadInt16();
        sbyte saveType = reader.ReadInt8();
        int id = reader.ReadInt32();
        byte[] body = reader.ReadBytes(dataLength - ItemPrefixBytes);

        return new InventoryItemData
        {
            DataLength = dataLength,
            RegistryId = registryId,
            SaveType = saveType,
            Id = id,
            Body = body
        };
    }

    private static void WriteItem(PlayerBlobWriter writer, InventoryItemData item)
    {
        writer.WriteInt32(ItemPrefixBytes + item.Body.Length);
        writer.WriteInt16(item.RegistryId);
        writer.WriteInt8(item.SaveType);
        writer.WriteInt32(item.Id);
        writer.WriteBytes(item.Body);
    }

    public static ItemContainerData Read(PlayerBlobReader reader)
    {
        string type = reader.ReadString();
        bool explored = reader.ReadBoolean();
        short groupCount = reader.ReadInt16();

        var data = new ItemContainerData
        {
            Type = type,
            Explored = explored
        };

        for (int i = 0; i < groupCount; i++)
        {
            int identical = reader.ReadInt32();
            InventoryItemData item = ReadItem(reader);
            var group = new ItemGroupData
            {
                Identical = identical,
                Item = item
            };
            for (int d = 1; d < identical; d++)
            {
                group.DuplicateIds.Add(reader.ReadInt32());
            }
            data.Groups.Add(group);
        }

        data.HasBeenLooted = reader.ReadBoolean();
        data.Capacity = reader.ReadInt32();
        return data;
    }

    public static void Write(PlayerBlobWriter writer, ItemContainerData data)
    {
        writer.WriteString(data.Type);
        writer.WriteBoolean(data.Explored);
        writer.WriteInt16(checked((short)data.Groups.Count));

        foreach (ItemGroupData group in data.Groups)
        {
            writer.WriteInt32(group.Identical);
            WriteItem(writer, group.Item);
            foreach (int dupId in group.DuplicateIds)
            {
                writer.WriteInt32(dupId);
            }
        }

        writer.WriteBoolean(data.HasBeenLooted);
        writer.WriteInt32(data.Capacity);
    }

    public List<InventoryItemData> FlattenItems()
    {
        var flat = new List<InventoryItemData>();
        foreach (ItemGroupData group in Groups)
        {
            for (int i = 0; i < group.Identical; i++)
            {
                if (i == 0)
                {
                    flat.Add(group.Item);
                }
                else
                {
                    int id = (i - 1) < group.DuplicateIds.Count ? group.DuplicateIds[i - 1] : group.Item.Id;
                    flat.Add(new InventoryItemData
                    {
                        DataLength = group.Item.DataLength,
                        RegistryId = group.Item.RegistryId,
                        SaveType = group.Item.SaveType,
                        Id = id,
                        Body = group.Item.Body
                    });
                }
            }
        }
        return flat;
    }

    public int CountItems()
    {
        int total = 0;
        foreach (ItemGroupData group in Groups)
        {
            total += group.Identical;
        }
        return total;
    }

    public static ItemHeaderInfo DecodeItemHeader(InventoryItemData item, int worldVersion)
    {
        var info = new ItemHeaderInfo();
        try
        {
            var reader = new PlayerBlobReader(item.Body);
            byte flags = reader.ReadUInt8();
            info.HeaderFlags = flags;

            if ((flags & ItemFlagCurrentUses) != 0)
            {
                info.CurrentUses = worldVersion >= SaveVersion.Gates.InventoryItemUsesWidened
                    ? reader.ReadInt32()
                    : reader.ReadInt16();
            }
            if ((flags & ItemFlagLegacy) != 0 && worldVersion < SaveVersion.Gates.InventoryItemUsesWidened)
            {
                reader.ReadInt8();
            }
            if ((flags & ItemFlagCondition) != 0)
            {
                info.Condition = reader.ReadInt8();
            }
            if ((flags & ItemFlagVisual) != 0)
            {
                ItemVisualData.Read(reader);
            }
            if ((flags & ItemFlagCustomColor) != 0)
            {
                reader.ReadBytes(4);
            }
            if ((flags & ItemFlagItemCapacity) != 0)
            {
                info.ItemCapacity = reader.ReadSingle();
            }

            if ((flags & ItemFlagExtended) != 0)
            {
                int ext = reader.ReadInt32();
                info.ExtendedFlags = ext;
                info.Activated = (ext & ItemExtActivated) != 0;

                if ((ext & ItemExtModData) != 0)
                {
                    LuaTable.Read(reader);
                }
                if ((ext & ItemExtRepaired) != 0)
                {
                    info.HaveBeenRepaired = reader.ReadInt16();
                }
                if ((ext & ItemExtCustomNameString) != 0)
                {
                    info.CustomName = reader.ReadString();
                }
            }

            info.Ok = true;
        }
        catch
        {
            info.Ok = false;
        }

        return info;
    }
}
