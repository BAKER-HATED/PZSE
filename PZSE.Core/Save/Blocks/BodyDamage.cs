using PZSE.Core.Binary;

namespace PZSE.Core.Save.Blocks;

public enum BodyPartType
{
    Hand_L = 0,
    Hand_R = 1,
    ForeArm_L = 2,
    ForeArm_R = 3,
    UpperArm_L = 4,
    UpperArm_R = 5,
    Torso_Upper = 6,
    Torso_Lower = 7,
    Head = 8,
    Neck = 9,
    Groin = 10,
    UpperLeg_L = 11,
    UpperLeg_R = 12,
    LowerLeg_L = 13,
    LowerLeg_R = 14,
    Foot_L = 15,
    Foot_R = 16
}

public sealed class BodyPartData
{
    public BodyPartType Type { get; set; }
    public bool Cut { get; set; }
    public bool Bitten { get; set; }
    public bool Scratched { get; set; }
    public bool Bandaged { get; set; }
    public bool Bleeding { get; set; }
    public bool DeepWounded { get; set; }
    public bool FakeInfected { get; set; }
    public bool Infected { get; set; }
    public float Health { get; set; }
    public float? BandageLife { get; set; }
    public bool InfectedWound { get; set; }
    public float? WoundInfectionLevel { get; set; }
    public float CutTime { get; set; }
    public float BiteTime { get; set; }
    public float ScratchTime { get; set; }
    public float BleedingTime { get; set; }
    public float AlcoholLevel { get; set; }
    public float AdditionalPain { get; set; }
    public float DeepWoundTime { get; set; }
    public bool HaveGlass { get; set; }
    public bool GetBandageXp { get; set; }
    public bool Stitched { get; set; }
    public float StitchTime { get; set; }
    public bool GetStitchXp { get; set; }
    public bool GetSplintXp { get; set; }
    public float FractureTime { get; set; }
    public bool Splint { get; set; }
    public float? SplintFactor { get; set; }
    public bool HaveBullet { get; set; }
    public float BurnTime { get; set; }
    public bool NeedBurnWash { get; set; }
    public float LastTimeBurnWash { get; set; }
    public string SplintItem { get; set; } = string.Empty;
    public string BandageType { get; set; } = string.Empty;
    public float CutTime2 { get; set; }
    public float Wetness { get; set; }
    public float Stiffness { get; set; }
    public float? ComfreyFactor { get; set; }
    public float? GarlicFactor { get; set; }
    public float? PlantainFactor { get; set; }
}

public sealed class ThermalNodeData
{
    public int BodyPartIndex { get; set; }
    public float Celcius { get; set; }
    public float SkinCelcius { get; set; }
    public float HeatDelta { get; set; }
    public float PrimaryDelta { get; set; }
    public float SecondaryDelta { get; set; }
    public float? Insulation { get; set; }
    public float? Windresist { get; set; }
    public float? BodyWetness { get; set; }
    public float? ClothingWetness { get; set; }
}

public sealed class ThermoregulatorData
{
    public float SetPoint { get; set; }
    public float MetabolicRate { get; set; }
    public float? MetabolicRateReal { get; set; }
    public float MetabolicTarget { get; set; }
    public float BodyHeatDelta { get; set; }
    public float CoreHeatDelta { get; set; }
    public float ThermalDamage { get; set; }
    public float DamageCounter { get; set; }
    public float? ThermalDuration { get; set; }
    public List<ThermalNodeData> Nodes { get; } = [];
}

public sealed class BodyDamageMainFields
{
    public float CatchACold { get; set; }
    public bool HasACold { get; set; }
    public float ColdStrength { get; set; }
    public int? TimeToSneezeOrCough { get; set; }
    public bool ReduceFakeInfection { get; set; }
    public float HealthFromFoodTimer { get; set; }
    public float PainReduction { get; set; }
    public float ColdReduction { get; set; }
    public float InfectionTime { get; set; }
    public float InfectionMortalityDuration { get; set; }
    public float ColdDamageStage { get; set; }
}

public sealed class BodyDamageData
{
    public static readonly IReadOnlyList<BodyPartType> OrderedPartTypes =
    [
        BodyPartType.Hand_L,
        BodyPartType.Hand_R,
        BodyPartType.ForeArm_L,
        BodyPartType.ForeArm_R,
        BodyPartType.UpperArm_L,
        BodyPartType.UpperArm_R,
        BodyPartType.Torso_Upper,
        BodyPartType.Torso_Lower,
        BodyPartType.Head,
        BodyPartType.Neck,
        BodyPartType.Groin,
        BodyPartType.UpperLeg_L,
        BodyPartType.UpperLeg_R,
        BodyPartType.LowerLeg_L,
        BodyPartType.LowerLeg_R,
        BodyPartType.Foot_L,
        BodyPartType.Foot_R
    ];

    public static string GetPartLabel(BodyPartType type) => type switch
    {
        BodyPartType.Hand_L => "Left Hand",
        BodyPartType.Hand_R => "Right Hand",
        BodyPartType.ForeArm_L => "Left Forearm",
        BodyPartType.ForeArm_R => "Right Forearm",
        BodyPartType.UpperArm_L => "Left Upper Arm",
        BodyPartType.UpperArm_R => "Right Upper Arm",
        BodyPartType.Torso_Upper => "Upper Torso",
        BodyPartType.Torso_Lower => "Lower Torso",
        BodyPartType.Head => "Head",
        BodyPartType.Neck => "Neck",
        BodyPartType.Groin => "Groin",
        BodyPartType.UpperLeg_L => "Left Thigh",
        BodyPartType.UpperLeg_R => "Right Thigh",
        BodyPartType.LowerLeg_L => "Left Shin",
        BodyPartType.LowerLeg_R => "Right Shin",
        BodyPartType.Foot_L => "Left Foot",
        BodyPartType.Foot_R => "Right Foot",
        _ => type.ToString()
    };

    public static double GetDamageModifier(BodyPartType type) => type switch
    {
        BodyPartType.Hand_L => 0.1,
        BodyPartType.Hand_R => 0.1,
        BodyPartType.ForeArm_L => 0.2,
        BodyPartType.ForeArm_R => 0.2,
        BodyPartType.UpperArm_L => 0.3,
        BodyPartType.UpperArm_R => 0.3,
        BodyPartType.Torso_Upper => 0.35,
        BodyPartType.Torso_Lower => 0.4,
        BodyPartType.Head => 0.6,
        BodyPartType.Neck => 0.7,
        BodyPartType.Groin => 0.4,
        BodyPartType.UpperLeg_L => 0.3,
        BodyPartType.UpperLeg_R => 0.3,
        BodyPartType.LowerLeg_L => 0.2,
        BodyPartType.LowerLeg_R => 0.2,
        BodyPartType.Foot_L => 0.2,
        BodyPartType.Foot_R => 0.2,
        _ => 0.0
    };

    public List<BodyPartData> Parts { get; } = [];
    public BodyDamageMainFields Main { get; set; } = new();
    public bool HasThermoregulator { get; set; }
    public ThermoregulatorData? Thermoregulator { get; set; }

    public static double CalculateOverallHealth(IEnumerable<BodyPartData> parts)
    {
        double totalDamage = 0;
        foreach (BodyPartData part in parts)
        {
            totalDamage += (100.0 - part.Health) * GetDamageModifier(part.Type);
        }

        if (totalDamage > 100.0)
        {
            totalDamage = 100.0;
        }

        return 100.0 - totalDamage;
    }

    public static BodyDamageData Read(PlayerBlobReader reader, int worldVersion)
    {
        var data = new BodyDamageData();

        foreach (BodyPartType type in OrderedPartTypes)
        {
            bool cut = reader.ReadBoolean();
            bool bitten = reader.ReadBoolean();
            bool scratched = reader.ReadBoolean();
            bool bandaged = reader.ReadBoolean();
            bool bleeding = reader.ReadBoolean();
            bool deepWounded = reader.ReadBoolean();
            bool fakeInfected = reader.ReadBoolean();
            bool infected = reader.ReadBoolean();
            float health = reader.ReadSingle();
            float? bandageLife = bandaged ? reader.ReadSingle() : null;
            bool infectedWound = reader.ReadBoolean();
            float? woundInfectionLevel = infectedWound ? reader.ReadSingle() : null;
            float cutTime = reader.ReadSingle();
            float biteTime = reader.ReadSingle();
            float scratchTime = reader.ReadSingle();
            float bleedingTime = reader.ReadSingle();
            float alcoholLevel = reader.ReadSingle();
            float additionalPain = reader.ReadSingle();
            float deepWoundTime = reader.ReadSingle();
            bool haveGlass = reader.ReadBoolean();
            bool getBandageXp = reader.ReadBoolean();
            bool stitched = reader.ReadBoolean();
            float stitchTime = reader.ReadSingle();
            bool getStitchXp = reader.ReadBoolean();
            bool getSplintXp = reader.ReadBoolean();
            float fractureTime = reader.ReadSingle();
            bool splint = reader.ReadBoolean();
            float? splintFactor = splint ? reader.ReadSingle() : null;
            bool haveBullet = reader.ReadBoolean();
            float burnTime = reader.ReadSingle();
            bool needBurnWash = reader.ReadBoolean();
            float lastTimeBurnWash = reader.ReadSingle();
            string splintItem = reader.ReadString();
            string bandageType = reader.ReadString();
            float cutTime2 = reader.ReadSingle();
            float wetness = reader.ReadSingle();
            float stiffness = reader.ReadSingle();

            float? comfreyFactor = null;
            float? garlicFactor = null;
            float? plantainFactor = null;
            if (worldVersion >= SaveVersion.Gates.BodyPartHerbalFactors)
            {
                comfreyFactor = reader.ReadSingle();
                garlicFactor = reader.ReadSingle();
                plantainFactor = reader.ReadSingle();
            }

            data.Parts.Add(new BodyPartData
            {
                Type = type,
                Cut = cut,
                Bitten = bitten,
                Scratched = scratched,
                Bandaged = bandaged,
                Bleeding = bleeding,
                DeepWounded = deepWounded,
                FakeInfected = fakeInfected,
                Infected = infected,
                Health = health,
                BandageLife = bandageLife,
                InfectedWound = infectedWound,
                WoundInfectionLevel = woundInfectionLevel,
                CutTime = cutTime,
                BiteTime = biteTime,
                ScratchTime = scratchTime,
                BleedingTime = bleedingTime,
                AlcoholLevel = alcoholLevel,
                AdditionalPain = additionalPain,
                DeepWoundTime = deepWoundTime,
                HaveGlass = haveGlass,
                GetBandageXp = getBandageXp,
                Stitched = stitched,
                StitchTime = stitchTime,
                GetStitchXp = getStitchXp,
                GetSplintXp = getSplintXp,
                FractureTime = fractureTime,
                Splint = splint,
                SplintFactor = splintFactor,
                HaveBullet = haveBullet,
                BurnTime = burnTime,
                NeedBurnWash = needBurnWash,
                LastTimeBurnWash = lastTimeBurnWash,
                SplintItem = splintItem,
                BandageType = bandageType,
                CutTime2 = cutTime2,
                Wetness = wetness,
                Stiffness = stiffness,
                ComfreyFactor = comfreyFactor,
                GarlicFactor = garlicFactor,
                PlantainFactor = plantainFactor
            });
        }

        data.Main = ReadMainFields(reader, worldVersion);
        data.HasThermoregulator = reader.ReadBoolean();
        data.Thermoregulator = data.HasThermoregulator ? ReadThermoregulator(reader, worldVersion) : null;
        return data;
    }

    public static void Write(PlayerBlobWriter writer, BodyDamageData data, int worldVersion)
    {
        const string bdSrc = "BodyDamage.save / characters/BodyDamage/BodyDamage.java:243";
        foreach (BodyPartData p in data.Parts)
        {
            writer.BeginScope($"part ({p.Type})", bdSrc);
            writer.Label("cut", bdSrc).WriteBoolean(p.Cut);
            writer.Label("bitten", bdSrc).WriteBoolean(p.Bitten);
            writer.Label("scratched", bdSrc).WriteBoolean(p.Scratched);
            writer.Label("bandaged", bdSrc).WriteBoolean(p.Bandaged);
            writer.Label("bleeding", bdSrc).WriteBoolean(p.Bleeding);
            writer.Label("deepWounded", bdSrc).WriteBoolean(p.DeepWounded);
            writer.Label("fakeInfected", bdSrc).WriteBoolean(p.FakeInfected);
            writer.Label("infected", bdSrc).WriteBoolean(p.Infected);
            writer.Label("health", bdSrc).WriteSingle(p.Health);
            if (p.Bandaged)
            {
                writer.Label("bandageLife", bdSrc, "bandaged").WriteSingle(p.BandageLife ?? 0f);
            }
            writer.Label("infectedWound", bdSrc).WriteBoolean(p.InfectedWound);
            if (p.InfectedWound)
            {
                writer.Label("woundInfectionLevel", bdSrc, "infectedWound").WriteSingle(p.WoundInfectionLevel ?? 0f);
            }
            writer.Label("cutTime", bdSrc).WriteSingle(p.CutTime);
            writer.Label("biteTime", bdSrc).WriteSingle(p.BiteTime);
            writer.Label("scratchTime", bdSrc).WriteSingle(p.ScratchTime);
            writer.Label("bleedingTime", bdSrc).WriteSingle(p.BleedingTime);
            writer.Label("alcoholLevel", bdSrc).WriteSingle(p.AlcoholLevel);
            writer.Label("additionalPain", bdSrc).WriteSingle(p.AdditionalPain);
            writer.Label("deepWoundTime", bdSrc).WriteSingle(p.DeepWoundTime);
            writer.Label("haveGlass", bdSrc).WriteBoolean(p.HaveGlass);
            writer.Label("getBandageXp", bdSrc).WriteBoolean(p.GetBandageXp);
            writer.Label("stitched", bdSrc).WriteBoolean(p.Stitched);
            writer.Label("stitchTime", bdSrc).WriteSingle(p.StitchTime);
            writer.Label("getStitchXp", bdSrc).WriteBoolean(p.GetStitchXp);
            writer.Label("getSplintXp", bdSrc).WriteBoolean(p.GetSplintXp);
            writer.Label("fractureTime", bdSrc).WriteSingle(p.FractureTime);
            writer.Label("splint", bdSrc).WriteBoolean(p.Splint);
            if (p.Splint)
            {
                writer.Label("splintFactor", bdSrc, "splint").WriteSingle(p.SplintFactor ?? 0f);
            }
            writer.Label("haveBullet", bdSrc).WriteBoolean(p.HaveBullet);
            writer.Label("burnTime", bdSrc).WriteSingle(p.BurnTime);
            writer.Label("needBurnWash", bdSrc).WriteBoolean(p.NeedBurnWash);
            writer.Label("lastTimeBurnWash", bdSrc).WriteSingle(p.LastTimeBurnWash);
            writer.Label("splintItem", bdSrc).WriteString(p.SplintItem);
            writer.Label("bandageType", bdSrc).WriteString(p.BandageType);
            writer.Label("cutTime2", bdSrc).WriteSingle(p.CutTime2);
            writer.Label("wetness", bdSrc).WriteSingle(p.Wetness);
            writer.Label("stiffness", bdSrc).WriteSingle(p.Stiffness);
            if (worldVersion >= SaveVersion.Gates.BodyPartHerbalFactors)
            {
                string cond = $"worldVersion >= {SaveVersion.Gates.BodyPartHerbalFactors}";
                writer.Label("comfreyFactor", bdSrc, cond).WriteSingle(p.ComfreyFactor ?? 0f);
                writer.Label("garlicFactor", bdSrc, cond).WriteSingle(p.GarlicFactor ?? 0f);
                writer.Label("plantainFactor", bdSrc, cond).WriteSingle(p.PlantainFactor ?? 0f);
            }
            writer.EndScope();
        }

        writer.BeginScope("mainFields", "BodyDamage.saveMainFields / BodyDamage.java:304");
        WriteMainFields(writer, data.Main, worldVersion);
        writer.EndScope();

        writer.Label("hasThermoregulator", bdSrc).WriteBoolean(data.HasThermoregulator);
        if (data.HasThermoregulator && data.Thermoregulator is not null)
        {
            writer.BeginScope("thermoregulator", "Thermoregulator.save");
            WriteThermoregulator(writer, data.Thermoregulator, worldVersion);
            writer.EndScope();
        }
    }

    private static BodyDamageMainFields ReadMainFields(PlayerBlobReader reader, int worldVersion)
    {
        return new BodyDamageMainFields
        {
            CatchACold = reader.ReadSingle(),
            HasACold = reader.ReadBoolean(),
            ColdStrength = reader.ReadSingle(),
            TimeToSneezeOrCough = worldVersion >= SaveVersion.Gates.TimeToSneezeOrCough
                ? reader.ReadInt32()
                : null,
            ReduceFakeInfection = reader.ReadBoolean(),
            HealthFromFoodTimer = reader.ReadSingle(),
            PainReduction = reader.ReadSingle(),
            ColdReduction = reader.ReadSingle(),
            InfectionTime = reader.ReadSingle(),
            InfectionMortalityDuration = reader.ReadSingle(),
            ColdDamageStage = reader.ReadSingle()
        };
    }

    private static void WriteMainFields(PlayerBlobWriter writer, BodyDamageMainFields main, int worldVersion)
    {
        const string src = "BodyDamage.saveMainFields / BodyDamage.java:304";
        writer.Label("catchACold", src).WriteSingle(main.CatchACold);
        writer.Label("hasACold", src).WriteBoolean(main.HasACold);
        writer.Label("coldStrength", src).WriteSingle(main.ColdStrength);
        if (worldVersion >= SaveVersion.Gates.TimeToSneezeOrCough)
        {
            writer.Label("timeToSneezeOrCough", src, $"worldVersion >= {SaveVersion.Gates.TimeToSneezeOrCough}")
                .WriteInt32(main.TimeToSneezeOrCough ?? 0);
        }
        writer.Label("reduceFakeInfection", src).WriteBoolean(main.ReduceFakeInfection);
        writer.Label("healthFromFoodTimer", src).WriteSingle(main.HealthFromFoodTimer);
        writer.Label("painReduction", src).WriteSingle(main.PainReduction);
        writer.Label("coldReduction", src).WriteSingle(main.ColdReduction);
        writer.Label("infectionTime", src).WriteSingle(main.InfectionTime);
        writer.Label("infectionMortalityDuration", src).WriteSingle(main.InfectionMortalityDuration);
        writer.Label("coldDamageStage", src).WriteSingle(main.ColdDamageStage);
    }

    private static ThermoregulatorData ReadThermoregulator(PlayerBlobReader reader, int worldVersion)
    {
        var data = new ThermoregulatorData
        {
            SetPoint = reader.ReadSingle(),
            MetabolicRate = reader.ReadSingle(),
            MetabolicRateReal = worldVersion >= SaveVersion.Gates.ThermoWetness ? reader.ReadSingle() : null,
            MetabolicTarget = reader.ReadSingle(),
            BodyHeatDelta = reader.ReadSingle(),
            CoreHeatDelta = reader.ReadSingle(),
            ThermalDamage = reader.ReadSingle(),
            DamageCounter = reader.ReadSingle(),
            ThermalDuration = worldVersion >= SaveVersion.Gates.ThermoDuration ? reader.ReadSingle() : null
        };

        int count = reader.ReadInt32();
        for (int i = 0; i < count; i++)
        {
            int bodyPartIndex = reader.ReadInt32();
            float celcius = reader.ReadSingle();
            float skinCelcius = reader.ReadSingle();
            float heatDelta = reader.ReadSingle();
            float primaryDelta = reader.ReadSingle();
            float secondaryDelta = reader.ReadSingle();
            float? insulation = worldVersion >= SaveVersion.Gates.ThermoNodeInsulation ? reader.ReadSingle() : null;
            float? windresist = null;
            float? bodyWetness = null;
            float? clothingWetness = null;
            if (worldVersion >= SaveVersion.Gates.ThermoWetness)
            {
                windresist = reader.ReadSingle();
                bodyWetness = reader.ReadSingle();
                clothingWetness = reader.ReadSingle();
            }

            data.Nodes.Add(new ThermalNodeData
            {
                BodyPartIndex = bodyPartIndex,
                Celcius = celcius,
                SkinCelcius = skinCelcius,
                HeatDelta = heatDelta,
                PrimaryDelta = primaryDelta,
                SecondaryDelta = secondaryDelta,
                Insulation = insulation,
                Windresist = windresist,
                BodyWetness = bodyWetness,
                ClothingWetness = clothingWetness
            });
        }

        return data;
    }

    private static void WriteThermoregulator(PlayerBlobWriter writer, ThermoregulatorData data, int worldVersion)
    {
        const string src = "Thermoregulator.save";
        writer.Label("setPoint", src).WriteSingle(data.SetPoint);
        writer.Label("metabolicRate", src).WriteSingle(data.MetabolicRate);
        if (worldVersion >= SaveVersion.Gates.ThermoWetness)
        {
            writer.Label("metabolicRateReal", src, $"worldVersion >= {SaveVersion.Gates.ThermoWetness}")
                .WriteSingle(data.MetabolicRateReal ?? 0f);
        }
        writer.Label("metabolicTarget", src).WriteSingle(data.MetabolicTarget);
        writer.Label("bodyHeatDelta", src).WriteSingle(data.BodyHeatDelta);
        writer.Label("coreHeatDelta", src).WriteSingle(data.CoreHeatDelta);
        writer.Label("thermalDamage", src).WriteSingle(data.ThermalDamage);
        writer.Label("damageCounter", src).WriteSingle(data.DamageCounter);
        if (worldVersion >= SaveVersion.Gates.ThermoDuration)
        {
            writer.Label("thermalDuration", src, $"worldVersion >= {SaveVersion.Gates.ThermoDuration}")
                .WriteSingle(data.ThermalDuration ?? 0f);
        }

        writer.Label("nodes.count", src).WriteInt32(data.Nodes.Count);
        foreach (ThermalNodeData node in data.Nodes)
        {
            writer.WriteInt32(node.BodyPartIndex);
            writer.WriteSingle(node.Celcius);
            writer.WriteSingle(node.SkinCelcius);
            writer.WriteSingle(node.HeatDelta);
            writer.WriteSingle(node.PrimaryDelta);
            writer.WriteSingle(node.SecondaryDelta);
            if (worldVersion >= SaveVersion.Gates.ThermoNodeInsulation)
            {
                writer.WriteSingle(node.Insulation ?? 0f);
            }
            if (worldVersion >= SaveVersion.Gates.ThermoWetness)
            {
                writer.WriteSingle(node.Windresist ?? 0f);
                writer.WriteSingle(node.BodyWetness ?? 0f);
                writer.WriteSingle(node.ClothingWetness ?? 0f);
            }
        }
    }
}
