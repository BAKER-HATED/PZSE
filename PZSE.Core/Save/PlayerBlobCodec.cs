using PZSE.Core.Binary;
using PZSE.Core.Save.Blocks;
using PZSE.Core.Trace;

namespace PZSE.Core.Save;

public sealed class MovingObjectData
{
    public sbyte Serialize { get; set; }
    public sbyte ObjectId { get; set; }
    public float OffsetX { get; set; }
    public float OffsetY { get; set; }
    public float X { get; set; }
    public float Y { get; set; }
    public float Z { get; set; }
    public int Direction { get; set; }
    public LuaTable? ModData { get; set; }
}

public sealed class ReadBookData
{
    public string FullType { get; set; } = string.Empty;
    public int AlreadyReadPages { get; set; }
}

public sealed class ReadLiteratureData
{
    public string Title { get; set; } = string.Empty;
    public int Day { get; set; }
}

public sealed class WornItemData
{
    public string Location { get; set; } = string.Empty;
    public short ItemIndex { get; set; }
}

public sealed class VehicleData
{
    public float X { get; set; }
    public float Y { get; set; }
    public sbyte Seat { get; set; }
    public bool EngineRunning { get; set; }
}

public sealed class CharacterFlags
{
    public bool UnlimitedCarry { get; set; }
    public bool BuildCheat { get; set; }
    public bool HealthCheat { get; set; }
    public bool MechanicsCheat { get; set; }
    public bool MovablesCheat { get; set; }
    public bool FarmingCheat { get; set; }
    public bool? FishingCheat { get; set; }
    public bool? CanUseBrushTool { get; set; }
    public bool? FastMoveCheat { get; set; }
    public bool TimedActionInstantCheat { get; set; }
    public bool UnlimitedEndurance { get; set; }
    public bool? UnlimitedAmmo { get; set; }
    public bool? KnowAllRecipes { get; set; }
    public bool Sneaking { get; set; }
    public bool DeathDragDown { get; set; }
}

public sealed record MechanicsItemEntry(long Key, long Value);

public sealed class PlayerBlob
{
    public int WorldVersion { get; set; }

    /* --- IsoMovingObject --- */
    public MovingObjectData MovingObject { get; set; } = new();

    /* --- IsoGameCharacter --- */
    public bool HasDescriptor { get; set; }
    public SurvivorDescData? Descriptor { get; set; }
    public HumanVisualData Visual { get; set; } = new();
    public ItemContainerData Inventory { get; set; } = new();
    public bool Asleep { get; set; }
    public float ForceWakeUpTime { get; set; }
    public StatsData Stats { get; set; } = new();
    public BodyDamageData BodyDamage { get; set; } = new();
    public XpData Xp { get; set; } = new();
    public int LeftHandItemIndex { get; set; }
    public int RightHandItemIndex { get; set; }
    public bool OnFire { get; set; }
    public float DepressEffect { get; set; }
    public float DepressFirstTakeTime { get; set; }
    public float BetaEffect { get; set; }
    public float BetaDelta { get; set; }
    public float PainEffect { get; set; }
    public float PainDelta { get; set; }
    public float SleepingTabletEffect { get; set; }
    public float SleepingTabletDelta { get; set; }
    public List<ReadBookData> ReadBooks { get; } = [];
    public float ReduceInfectionPower { get; set; }
    public List<string> KnownRecipes { get; } = [];
    public int LastHourSleeped { get; set; }
    public float TimeSinceLastSmoke { get; set; }
    public float BeardGrowTiming { get; set; }
    public float HairGrowTiming { get; set; }
    public CharacterFlags Flags { get; set; } = new();
    public List<ReadLiteratureData> ReadLiterature { get; } = [];
    public List<string>? ReadPrintMedia { get; set; }
    public long LastAnimalPet { get; set; }
    public PlayerCheatsData? PlayerCheats { get; set; }

    /* --- IsoPlayer --- */
    public double HoursSurvived { get; set; }
    public int ZombieKills { get; set; }
    public List<WornItemData> WornItems { get; } = [];
    public short PrimaryHandIndex { get; set; }
    public short SecondaryHandIndex { get; set; }
    public int SurvivorKills { get; set; }
    public NutritionData Nutrition { get; set; } = new();
    public bool AllChatMuted { get; set; }
    public string TagPrefix { get; set; } = string.Empty;
    public float TagColorR { get; set; }
    public float TagColorG { get; set; }
    public float TagColorB { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public bool ShowTag { get; set; }
    public bool FactionPvp { get; set; }
    public bool? AutoDrink { get; set; }
    public sbyte ExtraInfoFlags { get; set; }
    public PlayerCheatsData? ExtraInfoCheats { get; set; }
    public VehicleData? Vehicle { get; set; }
    public List<MechanicsItemEntry> MechanicsItem { get; } = [];
    public FitnessData Fitness { get; set; } = new();
    public List<short> AlreadyReadBook { get; } = [];
    public List<string> KnownMediaLines { get; } = [];
    public sbyte? VoiceType { get; set; }
    public CraftHistoryData? CraftHistory { get; set; }

    public byte[] TrailingBytes { get; set; } = [];
}

public sealed record ParseResult(
    PlayerBlob? Player,
    Exception? Error,
    int? ErrorOffset,
    int Length);

public sealed class PlayerBlobParseException(string message, int offset, Exception? innerException = null)
    : Exception(message, innerException)
{
    public int Offset { get; } = offset;
}

/// <summary>
/// Top-level player BLOB codec (<c>IsoPlayer.save</c> / <c>IsoGameCharacter.save</c> / <c>IsoMovingObject.save</c>).
/// </summary>
public static class PlayerBlobCodec
{
    public static PlayerBlob Parse(ReadOnlyMemory<byte> blob, int worldVersion)
    {
        var reader = new PlayerBlobReader(blob);
        try
        {
            return ReadPlayer(reader, worldVersion);
        }
        catch (Exception ex)
        {
            int offset = ex is BinaryReadException bre ? bre.Offset : reader.Position;
            throw new PlayerBlobParseException(
                $"Failed to parse player BLOB at offset {offset} (0x{offset:x}): {ex.Message}",
                offset,
                ex);
        }
    }

    public static ParseResult TryParse(ReadOnlyMemory<byte> blob, int worldVersion)
    {
        try
        {
            return new ParseResult(Parse(blob, worldVersion), null, null, blob.Length);
        }
        catch (Exception ex)
        {
            return new ParseResult(
                null,
                ex,
                ex is PlayerBlobParseException pbe ? pbe.Offset : null,
                blob.Length);
        }
    }

    private static PlayerBlob ReadPlayer(PlayerBlobReader reader, int worldVersion)
    {
        /* IsoPlayer.load reads these two before delegating to super.load. */
        sbyte serialize = reader.ReadInt8();
        sbyte objectId = reader.ReadInt8();

        /* IsoMovingObject.load */
        var movingObject = new MovingObjectData
        {
            Serialize = serialize,
            ObjectId = objectId,
            OffsetX = reader.ReadSingle(),
            OffsetY = reader.ReadSingle(),
            X = reader.ReadSingle(),
            Y = reader.ReadSingle(),
            Z = reader.ReadSingle(),
            Direction = reader.ReadInt32(),
            ModData = reader.ReadBoolean() ? LuaTable.Read(reader) : null
        };

        /* IsoGameCharacter.load */
        bool hasDescriptor = reader.ReadBoolean();
        SurvivorDescData? descriptor = hasDescriptor ? SurvivorDescData.Read(reader, worldVersion) : null;
        HumanVisualData visual = HumanVisualData.Read(reader);
        ItemContainerData inventory = ItemContainerData.Read(reader);
        bool asleep = reader.ReadBoolean();
        float forceWakeUpTime = reader.ReadSingle();

        StatsData stats = StatsData.Read(reader);
        BodyDamageData bodyDamage = BodyDamageData.Read(reader, worldVersion);
        XpData xp = XpData.Read(reader);
        int leftHandItemIndex = reader.ReadInt32();
        int rightHandItemIndex = reader.ReadInt32();

        bool onFire = reader.ReadBoolean();
        float depressEffect = reader.ReadSingle();
        float depressFirstTakeTime = reader.ReadSingle();
        float betaEffect = reader.ReadSingle();
        float betaDelta = reader.ReadSingle();
        float painEffect = reader.ReadSingle();
        float painDelta = reader.ReadSingle();
        float sleepingTabletEffect = reader.ReadSingle();
        float sleepingTabletDelta = reader.ReadSingle();

        var player = new PlayerBlob
        {
            WorldVersion = worldVersion,
            MovingObject = movingObject,
            HasDescriptor = hasDescriptor,
            Descriptor = descriptor,
            Visual = visual,
            Inventory = inventory,
            Asleep = asleep,
            ForceWakeUpTime = forceWakeUpTime,
            Stats = stats,
            BodyDamage = bodyDamage,
            Xp = xp,
            LeftHandItemIndex = leftHandItemIndex,
            RightHandItemIndex = rightHandItemIndex,
            OnFire = onFire,
            DepressEffect = depressEffect,
            DepressFirstTakeTime = depressFirstTakeTime,
            BetaEffect = betaEffect,
            BetaDelta = betaDelta,
            PainEffect = painEffect,
            PainDelta = painDelta,
            SleepingTabletEffect = sleepingTabletEffect,
            SleepingTabletDelta = sleepingTabletDelta
        };

        int numBooks = reader.ReadInt32();
        for (int i = 0; i < numBooks; i++)
        {
            player.ReadBooks.Add(new ReadBookData
            {
                FullType = reader.ReadString(),
                AlreadyReadPages = reader.ReadInt32()
            });
        }

        player.ReduceInfectionPower = reader.ReadSingle();

        int numRecipes = reader.ReadInt32();
        for (int i = 0; i < numRecipes; i++)
        {
            player.KnownRecipes.Add(reader.ReadString());
        }

        player.LastHourSleeped = reader.ReadInt32();
        player.TimeSinceLastSmoke = reader.ReadSingle();
        player.BeardGrowTiming = reader.ReadSingle();
        player.HairGrowTiming = reader.ReadSingle();

        var flags = new CharacterFlags
        {
            UnlimitedCarry = reader.ReadBoolean(),
            BuildCheat = reader.ReadBoolean(),
            HealthCheat = reader.ReadBoolean(),
            MechanicsCheat = reader.ReadBoolean(),
            MovablesCheat = reader.ReadBoolean(),
            FarmingCheat = reader.ReadBoolean(),
            FishingCheat = worldVersion >= SaveVersion.Gates.FishingCheat ? reader.ReadBoolean() : null,
            CanUseBrushTool = worldVersion >= SaveVersion.Gates.BrushToolAndFastMove ? reader.ReadBoolean() : null,
            FastMoveCheat = worldVersion >= SaveVersion.Gates.BrushToolAndFastMove ? reader.ReadBoolean() : null,
            TimedActionInstantCheat = reader.ReadBoolean(),
            UnlimitedEndurance = reader.ReadBoolean(),
            UnlimitedAmmo = worldVersion >= SaveVersion.Gates.UnlimitedAmmoAndRecipes ? reader.ReadBoolean() : null,
            KnowAllRecipes = worldVersion >= SaveVersion.Gates.UnlimitedAmmoAndRecipes ? reader.ReadBoolean() : null,
            Sneaking = reader.ReadBoolean(),
            DeathDragDown = reader.ReadBoolean()
        };
        player.Flags = flags;

        int literatureCount = reader.ReadInt32();
        for (int i = 0; i < literatureCount; i++)
        {
            player.ReadLiterature.Add(new ReadLiteratureData
            {
                Title = reader.ReadString(),
                Day = reader.ReadInt32()
            });
        }

        if (worldVersion >= SaveVersion.Gates.ReadPrintMedia)
        {
            int count = reader.ReadInt32();
            player.ReadPrintMedia = new List<string>(count);
            for (int i = 0; i < count; i++)
            {
                player.ReadPrintMedia.Add(reader.ReadString());
            }
        }

        player.LastAnimalPet = reader.ReadInt64();
        player.PlayerCheats = worldVersion >= SaveVersion.Gates.PlayerCheats
            ? PlayerCheatsData.Read(reader)
            : null;

        /* IsoPlayer.load continues */
        player.HoursSurvived = reader.ReadDouble();
        player.ZombieKills = reader.ReadInt32();

        sbyte wornItemCount = reader.ReadInt8();
        for (int i = 0; i < wornItemCount; i++)
        {
            player.WornItems.Add(new WornItemData
            {
                Location = reader.ReadString(),
                ItemIndex = reader.ReadInt16()
            });
        }

        player.PrimaryHandIndex = reader.ReadInt16();
        player.SecondaryHandIndex = reader.ReadInt16();
        player.SurvivorKills = reader.ReadInt32();
        player.Nutrition = NutritionData.Read(reader);
        player.AllChatMuted = reader.ReadBoolean();
        player.TagPrefix = reader.ReadString();
        player.TagColorR = reader.ReadSingle();
        player.TagColorG = reader.ReadSingle();
        player.TagColorB = reader.ReadSingle();
        player.DisplayName = reader.ReadString();
        player.ShowTag = reader.ReadBoolean();
        player.FactionPvp = reader.ReadBoolean();
        player.AutoDrink = worldVersion >= SaveVersion.Gates.AutoDrink ? reader.ReadBoolean() : null;
        if (worldVersion >= SaveVersion.Gates.ExtraInfoFlagsAsPlayerCheats)
        {
            player.ExtraInfoCheats = PlayerCheatsData.Read(reader);
        }
        else
        {
            player.ExtraInfoFlags = reader.ReadInt8();
        }

        player.Vehicle = reader.ReadBoolean()
            ? new VehicleData
            {
                X = reader.ReadSingle(),
                Y = reader.ReadSingle(),
                Seat = reader.ReadInt8(),
                EngineRunning = reader.ReadBoolean()
            }
            : null;

        int mechanicsCount = reader.ReadInt32();
        for (int i = 0; i < mechanicsCount; i++)
        {
            player.MechanicsItem.Add(new MechanicsItemEntry(reader.ReadInt64(), reader.ReadInt64()));
        }

        player.Fitness = FitnessData.Read(reader);

        short alreadyReadBookCount = reader.ReadInt16();
        for (int i = 0; i < alreadyReadBookCount; i++)
        {
            player.AlreadyReadBook.Add(reader.ReadInt16());
        }

        short knownMediaCount = reader.ReadInt16();
        for (int i = 0; i < knownMediaCount; i++)
        {
            player.KnownMediaLines.Add(reader.ReadString());
        }

        player.VoiceType = worldVersion >= SaveVersion.Gates.VoiceType ? reader.ReadInt8() : null;
        player.CraftHistory = worldVersion >= SaveVersion.Gates.CraftHistory
            ? CraftHistoryData.Read(reader)
            : null;

        player.TrailingBytes = reader.ReadBytes(reader.Remaining);
        return player;
    }

    public static byte[] Serialize(PlayerBlob player, int? worldVersion = null, TraceCollector? tracer = null)
    {
        int version = worldVersion ?? player.WorldVersion;
        var writer = new PlayerBlobWriter(64 * 1024);
        if (tracer is not null) writer.SetTracer(tracer);

        const string MO = "IsoMovingObject.save / iso/IsoMovingObject.java:686";
        const string GC = "IsoGameCharacter.save / characters/IsoGameCharacter.java:6024";
        const string PL = "IsoPlayer.save / characters/IsoPlayer.java:1456";

        writer.BeginScope("IsoMovingObject", MO);
        writer.Label("serialize", "IsoObject.Serialize()").WriteInt8(player.MovingObject.Serialize);
        writer.Label("objectID", "IsoObject.factoryGetClassID(getObjectName())").WriteInt8(player.MovingObject.ObjectId);
        writer.Label("offsetX", MO).WriteSingle(player.MovingObject.OffsetX);
        writer.Label("offsetY", MO).WriteSingle(player.MovingObject.OffsetY);
        writer.Label("x", MO).WriteSingle(player.MovingObject.X);
        writer.Label("y", MO).WriteSingle(player.MovingObject.Y);
        writer.Label("z", MO).WriteSingle(player.MovingObject.Z);
        writer.Label("direction (IsoDirections ordinal)", MO).WriteInt32(player.MovingObject.Direction);
        if (player.MovingObject.ModData is not null)
        {
            writer.Label("hasModData", MO).WriteBoolean(true);
            writer.BeginScope("modData (KahluaTable)", "KahluaTableImpl.save / se.krka.kahlua");
            LuaTable.Write(writer, player.MovingObject.ModData);
            writer.EndScope();
        }
        else
        {
            writer.Label("hasModData", MO).WriteBoolean(false);
        }
        writer.EndScope();

        writer.BeginScope("IsoGameCharacter", GC);
        writer.Label("hasDescriptor", GC).WriteBoolean(player.HasDescriptor);
        if (player.HasDescriptor && player.Descriptor is not null)
        {
            writer.BeginScope("descriptor (SurvivorDesc)", "SurvivorDesc.save / characters/SurvivorDesc.java");
            SurvivorDescData.Write(writer, player.Descriptor, version);
            writer.EndScope();
        }

        writer.BeginScope("visual (HumanVisual)", "HumanVisual.save / characters/HumanVisual.java");
        HumanVisualData.Write(writer, player.Visual);
        writer.EndScope();

        writer.BeginScope("inventory (ItemContainer)", "ItemContainer.save / inventory/ItemContainer.java:2409");
        ItemContainerData.Write(writer, player.Inventory);
        writer.EndScope();

        writer.Label("asleep", GC).WriteBoolean(player.Asleep);
        writer.Label("forceWakeUpTime", GC).WriteSingle(player.ForceWakeUpTime);

        writer.BeginScope("stats (Stats)", "Stats.save / characters/Stats.java");
        StatsData.Write(writer, player.Stats);
        writer.EndScope();

        writer.BeginScope("bodyDamage (BodyDamage)", "BodyDamage.save / characters/BodyDamage/BodyDamage.java:243");
        BodyDamageData.Write(writer, player.BodyDamage, version);
        writer.EndScope();

        writer.BeginScope("xp (IsoGameCharacter.XP)", "XP.save / characters/IsoGameCharacter.java:18349");
        XpData.Write(writer, player.Xp);
        writer.EndScope();

        writer.Label("leftHandItem (inventory index)", GC).WriteInt32(player.LeftHandItemIndex);
        writer.Label("rightHandItem (inventory index)", GC).WriteInt32(player.RightHandItemIndex);

        writer.Label("onFire", GC).WriteBoolean(player.OnFire);
        writer.Label("depressEffect", GC).WriteSingle(player.DepressEffect);
        writer.Label("depressFirstTakeTime", GC).WriteSingle(player.DepressFirstTakeTime);
        writer.Label("betaEffect", GC).WriteSingle(player.BetaEffect);
        writer.Label("betaDelta", GC).WriteSingle(player.BetaDelta);
        writer.Label("painEffect", GC).WriteSingle(player.PainEffect);
        writer.Label("painDelta", GC).WriteSingle(player.PainDelta);
        writer.Label("sleepingTabletEffect", GC).WriteSingle(player.SleepingTabletEffect);
        writer.Label("sleepingTabletDelta", GC).WriteSingle(player.SleepingTabletDelta);

        writer.BeginScope("readBooks", GC);
        writer.Label("count", GC).WriteInt32(player.ReadBooks.Count);
        foreach (ReadBookData book in player.ReadBooks)
        {
            writer.Label("fullType", GC).WriteString(book.FullType);
            writer.Label("alreadyReadPages", GC).WriteInt32(book.AlreadyReadPages);
        }
        writer.EndScope();

        writer.Label("reduceInfectionPower", GC).WriteSingle(player.ReduceInfectionPower);

        writer.BeginScope("knownRecipes", GC);
        writer.Label("count", GC).WriteInt32(player.KnownRecipes.Count);
        foreach (string recipe in player.KnownRecipes)
        {
            writer.Label("recipe", GC).WriteString(recipe);
        }
        writer.EndScope();

        writer.Label("lastHourSleeped", GC).WriteInt32(player.LastHourSleeped);
        writer.Label("timeSinceLastSmoke", GC).WriteSingle(player.TimeSinceLastSmoke);
        writer.Label("beardGrowTiming", GC).WriteSingle(player.BeardGrowTiming);
        writer.Label("hairGrowTiming", GC).WriteSingle(player.HairGrowTiming);

        writer.BeginScope("cheat flags", GC);
        writer.Label("unlimitedCarry", GC).WriteBoolean(player.Flags.UnlimitedCarry);
        writer.Label("buildCheat", GC).WriteBoolean(player.Flags.BuildCheat);
        writer.Label("healthCheat", GC).WriteBoolean(player.Flags.HealthCheat);
        writer.Label("mechanicsCheat", GC).WriteBoolean(player.Flags.MechanicsCheat);
        writer.Label("movablesCheat", GC).WriteBoolean(player.Flags.MovablesCheat);
        writer.Label("farmingCheat", GC).WriteBoolean(player.Flags.FarmingCheat);
        if (version >= SaveVersion.Gates.FishingCheat)
        {
            writer.Label("fishingCheat", GC, $"worldVersion >= {SaveVersion.Gates.FishingCheat}")
                .WriteBoolean(player.Flags.FishingCheat ?? false);
        }
        if (version >= SaveVersion.Gates.BrushToolAndFastMove)
        {
            string cond = $"worldVersion >= {SaveVersion.Gates.BrushToolAndFastMove}";
            writer.Label("canUseBrushTool", GC, cond).WriteBoolean(player.Flags.CanUseBrushTool ?? false);
            writer.Label("fastMoveCheat", GC, cond).WriteBoolean(player.Flags.FastMoveCheat ?? false);
        }
        writer.Label("timedActionInstantCheat", GC).WriteBoolean(player.Flags.TimedActionInstantCheat);
        writer.Label("unlimitedEndurance", GC).WriteBoolean(player.Flags.UnlimitedEndurance);
        if (version >= SaveVersion.Gates.UnlimitedAmmoAndRecipes)
        {
            string cond = $"worldVersion >= {SaveVersion.Gates.UnlimitedAmmoAndRecipes}";
            writer.Label("unlimitedAmmo", GC, cond).WriteBoolean(player.Flags.UnlimitedAmmo ?? false);
            writer.Label("knowAllRecipes", GC, cond).WriteBoolean(player.Flags.KnowAllRecipes ?? false);
        }
        writer.Label("sneaking", GC).WriteBoolean(player.Flags.Sneaking);
        writer.Label("deathDragDown", GC).WriteBoolean(player.Flags.DeathDragDown);
        writer.EndScope();

        writer.BeginScope("readLiterature", GC);
        writer.Label("count", GC).WriteInt32(player.ReadLiterature.Count);
        foreach (ReadLiteratureData entry in player.ReadLiterature)
        {
            writer.Label("title", GC).WriteString(entry.Title);
            writer.Label("day", GC).WriteInt32(entry.Day);
        }
        writer.EndScope();

        if (version >= SaveVersion.Gates.ReadPrintMedia)
        {
            List<string> media = player.ReadPrintMedia ?? [];
            writer.BeginScope("readPrintMedia", GC, $"worldVersion >= {SaveVersion.Gates.ReadPrintMedia}");
            writer.Label("count", GC).WriteInt32(media.Count);
            foreach (string id in media)
            {
                writer.Label("mediaId", GC).WriteString(id);
            }
            writer.EndScope();
        }

        writer.Label("lastAnimalPet", GC).WriteInt64(player.LastAnimalPet);
        if (version >= SaveVersion.Gates.PlayerCheats)
        {
            writer.BeginScope("playerCheats", "PlayerCheats.save", $"worldVersion >= {SaveVersion.Gates.PlayerCheats}");
            PlayerCheatsData.Write(writer, player.PlayerCheats ?? new PlayerCheatsData());
            writer.EndScope();
        }
        writer.EndScope();

        writer.BeginScope("IsoPlayer", PL);
        writer.Label("hoursSurvived", PL).WriteDouble(player.HoursSurvived);
        writer.Label("zombieKills", PL).WriteInt32(player.ZombieKills);

        writer.BeginScope("wornItems", PL);
        writer.Label("count", PL).WriteInt8(checked((sbyte)player.WornItems.Count));
        foreach (WornItemData worn in player.WornItems)
        {
            writer.Label("bodyLocation", PL).WriteString(worn.Location);
            writer.Label("itemIndex", PL).WriteInt16(worn.ItemIndex);
        }
        writer.EndScope();

        writer.Label("primaryHandItem (index)", PL).WriteInt16(player.PrimaryHandIndex);
        writer.Label("secondaryHandItem (index)", PL).WriteInt16(player.SecondaryHandIndex);
        writer.Label("survivorKills", PL).WriteInt32(player.SurvivorKills);

        writer.BeginScope("nutrition (Nutrition)", "Nutrition.save / characters/BodyDamage/Nutrition.java");
        NutritionData.Write(writer, player.Nutrition);
        writer.EndScope();

        writer.Label("allChatMuted", PL).WriteBoolean(player.AllChatMuted);
        writer.Label("tagPrefix", PL).WriteString(player.TagPrefix);
        writer.Label("tagColor.r", PL).WriteSingle(player.TagColorR);
        writer.Label("tagColor.g", PL).WriteSingle(player.TagColorG);
        writer.Label("tagColor.b", PL).WriteSingle(player.TagColorB);
        writer.Label("displayName", PL).WriteString(player.DisplayName);
        writer.Label("showTag", PL).WriteBoolean(player.ShowTag);
        writer.Label("factionPvp", PL).WriteBoolean(player.FactionPvp);
        if (version >= SaveVersion.Gates.AutoDrink)
        {
            writer.Label("autoDrink", PL, $"worldVersion >= {SaveVersion.Gates.AutoDrink}")
                .WriteBoolean(player.AutoDrink ?? false);
        }
        if (version >= SaveVersion.Gates.ExtraInfoFlagsAsPlayerCheats)
        {
            writer.BeginScope(
                "extraInfoFlags (PlayerCheats)",
                "PlayerCheats.save / characters/PlayerCheats.java",
                $"worldVersion >= {SaveVersion.Gates.ExtraInfoFlagsAsPlayerCheats}");
            PlayerCheatsData.Write(writer, player.ExtraInfoCheats ?? new PlayerCheatsData());
            writer.EndScope();
        }
        else
        {
            writer.Label("extraInfoFlags", PL).WriteInt8(player.ExtraInfoFlags);
        }

        if (player.Vehicle is not null)
        {
            writer.Label("hasVehicle", PL).WriteBoolean(true);
            writer.BeginScope("vehicle", PL);
            writer.Label("x", PL).WriteSingle(player.Vehicle.X);
            writer.Label("y", PL).WriteSingle(player.Vehicle.Y);
            writer.Label("seat", PL).WriteInt8(player.Vehicle.Seat);
            writer.Label("engineRunning", PL).WriteBoolean(player.Vehicle.EngineRunning);
            writer.EndScope();
        }
        else
        {
            writer.Label("hasVehicle", PL).WriteBoolean(false);
        }

        writer.BeginScope("mechanicsItem", PL);
        writer.Label("count", PL).WriteInt32(player.MechanicsItem.Count);
        foreach (MechanicsItemEntry entry in player.MechanicsItem)
        {
            writer.Label("key", PL).WriteInt64(entry.Key);
            writer.Label("value", PL).WriteInt64(entry.Value);
        }
        writer.EndScope();

        writer.BeginScope("fitness (Fitness)", "Fitness.save / characters/Fitness.java");
        FitnessData.Write(writer, player.Fitness);
        writer.EndScope();

        writer.BeginScope("alreadyReadBook", PL);
        writer.Label("count", PL).WriteInt16(checked((short)player.AlreadyReadBook.Count));
        foreach (short id in player.AlreadyReadBook)
        {
            writer.Label("registryID", PL).WriteInt16(id);
        }
        writer.EndScope();

        writer.BeginScope("knownMediaLines", PL);
        writer.Label("count", PL).WriteInt16(checked((short)player.KnownMediaLines.Count));
        foreach (string line in player.KnownMediaLines)
        {
            writer.Label("line", PL).WriteString(line);
        }
        writer.EndScope();

        if (version >= SaveVersion.Gates.VoiceType)
        {
            writer.Label("voiceType", PL, $"worldVersion >= {SaveVersion.Gates.VoiceType}")
                .WriteInt8(player.VoiceType ?? 0);
        }
        if (version >= SaveVersion.Gates.CraftHistory)
        {
            writer.BeginScope("craftHistory (PlayerCraftHistory)", "PlayerCraftHistory.save",
                $"worldVersion >= {SaveVersion.Gates.CraftHistory}");
            CraftHistoryData.Write(writer, player.CraftHistory ?? new CraftHistoryData());
            writer.EndScope();
        }
        writer.EndScope();

        if (player.TrailingBytes.Length > 0)
        {
            writer.Label("unparsed trailing bytes").WriteBytes(player.TrailingBytes);
        }

        tracer?.Finish(writer.Position);
        return writer.ToArray();
    }

    public static TraceNode Trace(PlayerBlob player, int? worldVersion = null)
    {
        var tracer = new TraceCollector();
        Serialize(player, worldVersion, tracer);
        return tracer.Root;
    }
}
