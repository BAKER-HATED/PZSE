using System.Linq.Expressions;
using PZSE.Core.Save.Blocks;

namespace PZSE.Core.Save.Ops;

public sealed record FieldChange(
    string Path,
    string Label,
    object? Before,
    object? After);

public sealed record OperationResult(IReadOnlyList<FieldChange> Changes);

/// <summary>
/// Health and death repair operations derived from Project Zomboid's damage/death semantics.
/// </summary>
public static class HealthOps
{
    private static readonly (string Id, string Reason)[] HarmfulStats =
    [
        ("Pain", "recomputed from body parts each tick (BodyDamage.java:2360)"),
        ("Panic", "panic moodle"),
        ("Poison", "applies damage while the SICK moodle is set (BodyDamage.java:2264)"),
        ("Sickness", "illness state"),
        ("FoodSickness", "level 4 SICK moodle applies damage (BodyDamage.java:2290)"),
        ("ZombieInfection", "infection progress; forced to max on death by infection"),
        ("ZombieFever", "fake-infection progress (BodyDamage.java:2194)"),
        ("Intoxication", "drunkenness"),
        ("Stress", "stress"),
        ("Wetness", "feeds the cold/hypothermia system")
    ];

    private static readonly string[] SurvivalStats =
    [
        "Hunger",
        "Thirst",
        "Fatigue",
        "Endurance"
    ];

    private sealed class ChangeRecorder
    {
        public List<FieldChange> Changes { get; } = [];

        public void Set<T>(T before, T value, Action<T> setter, string path, string label)
        {
            if (EqualityComparer<T>.Default.Equals(before, value)) return;
            setter(value);
            Changes.Add(new FieldChange(path, label, before, value));
        }
    }

    private static void HealBodyPart(ChangeRecorder recorder, BodyPartData part)
    {
        string label = BodyDamageData.GetPartLabel(part.Type);
        string P(string field) => $"bodyDamage.parts.{part.Type}.{field}";

        recorder.Set(part.Health, 100f, v => part.Health = v, P("health"), $"{label} health");

        /* Wounds */
        recorder.Set(part.Cut, false, v => part.Cut = v, P("cut"), $"{label} cut");
        recorder.Set(part.CutTime, 0f, v => part.CutTime = v, P("cutTime"), $"{label} cut time");
        recorder.Set(part.CutTime2, 0f, v => part.CutTime2 = v, P("cutTime2"), $"{label} cut time");
        recorder.Set(part.Bitten, false, v => part.Bitten = v, P("bitten"), $"{label} bitten");
        recorder.Set(part.BiteTime, 0f, v => part.BiteTime = v, P("biteTime"), $"{label} bite time");
        recorder.Set(part.Scratched, false, v => part.Scratched = v, P("scratched"), $"{label} scratched");
        recorder.Set(part.ScratchTime, 0f, v => part.ScratchTime = v, P("scratchTime"), $"{label} scratch time");
        recorder.Set(part.DeepWounded, false, v => part.DeepWounded = v, P("deepWounded"), $"{label} deep wound");
        recorder.Set(part.DeepWoundTime, 0f, v => part.DeepWoundTime = v, P("deepWoundTime"), $"{label} deep wound time");

        /* Bleeding */
        recorder.Set(part.Bleeding, false, v => part.Bleeding = v, P("bleeding"), $"{label} bleeding");
        recorder.Set(part.BleedingTime, 0f, v => part.BleedingTime = v, P("bleedingTime"), $"{label} bleeding time");

        /* Fractures, burns and lodged objects */
        recorder.Set(part.FractureTime, 0f, v => part.FractureTime = v, P("fractureTime"), $"{label} fracture");
        recorder.Set(part.BurnTime, 0f, v => part.BurnTime = v, P("burnTime"), $"{label} burn");
        recorder.Set(part.NeedBurnWash, false, v => part.NeedBurnWash = v, P("needBurnWash"), $"{label} needs burn wash");
        recorder.Set(part.HaveGlass, false, v => part.HaveGlass = v, P("haveGlass"), $"{label} lodged glass");
        recorder.Set(part.HaveBullet, false, v => part.HaveBullet = v, P("haveBullet"), $"{label} lodged bullet");

        /* Infection */
        recorder.Set(part.Infected, false, v => part.Infected = v, P("infected"), $"{label} zombie infection");
        recorder.Set(part.FakeInfected, false, v => part.FakeInfected = v, P("fakeInfected"), $"{label} suspected infection");
        recorder.Set(part.InfectedWound, false, v => part.InfectedWound = v, P("infectedWound"), $"{label} wound infection");
        recorder.Set(part.WoundInfectionLevel, null, v => part.WoundInfectionLevel = v, P("woundInfectionLevel"), $"{label} wound infection level");

        /* Pain & stiffness */
        recorder.Set(part.AdditionalPain, 0f, v => part.AdditionalPain = v, P("additionalPain"), $"{label} additional pain");
        recorder.Set(part.Stiffness, 0f, v => part.Stiffness = v, P("stiffness"), $"{label} stiffness");

        /* Treatment state */
        recorder.Set(part.Stitched, false, v => part.Stitched = v, P("stitched"), $"{label} stitched");
        recorder.Set(part.StitchTime, 0f, v => part.StitchTime = v, P("stitchTime"), $"{label} stitch time");
        recorder.Set(part.Splint, false, v => part.Splint = v, P("splint"), $"{label} splint");
        recorder.Set(part.SplintFactor, null, v => part.SplintFactor = v, P("splintFactor"), $"{label} splint factor");
        recorder.Set(part.SplintItem, string.Empty, v => part.SplintItem = v, P("splintItem"), $"{label} splint item");
        recorder.Set(part.Bandaged, false, v => part.Bandaged = v, P("bandaged"), $"{label} bandaged");
        recorder.Set(part.BandageLife, null, v => part.BandageLife = v, P("bandageLife"), $"{label} bandage life");
        recorder.Set(part.BandageType, string.Empty, v => part.BandageType = v, P("bandageType"), $"{label} bandage type");
        recorder.Set(part.GetBandageXp, false, v => part.GetBandageXp = v, P("getBandageXp"), $"{label} pending bandage XP");
        recorder.Set(part.GetStitchXp, false, v => part.GetStitchXp = v, P("getStitchXp"), $"{label} pending stitch XP");
        recorder.Set(part.GetSplintXp, false, v => part.GetSplintXp = v, P("getSplintXp"), $"{label} pending splint XP");

        /* Topical treatments */
        recorder.Set(part.AlcoholLevel, 0f, v => part.AlcoholLevel = v, P("alcoholLevel"), $"{label} disinfectant");
        if (part.ComfreyFactor is not null)
        {
            recorder.Set(part.ComfreyFactor, 0f, v => part.ComfreyFactor = v, P("comfreyFactor"), $"{label} comfrey");
        }
        if (part.GarlicFactor is not null)
        {
            recorder.Set(part.GarlicFactor, 0f, v => part.GarlicFactor = v, P("garlicFactor"), $"{label} garlic");
        }
        if (part.PlantainFactor is not null)
        {
            recorder.Set(part.PlantainFactor, 0f, v => part.PlantainFactor = v, P("plantainFactor"), $"{label} plantain");
        }
    }

    private static void HealCommon(PlayerBlob player, ChangeRecorder recorder, bool resetSurvivalNeeds)
    {
        foreach (BodyPartData part in player.BodyDamage.Parts)
        {
            HealBodyPart(recorder, part);
        }

        BodyDamageMainFields main = player.BodyDamage.Main;

        recorder.Set(main.InfectionTime, -1f, v => main.InfectionTime = v, "bodyDamage.infectionTime", "Infection start time");
        recorder.Set(main.InfectionMortalityDuration, -1f, v => main.InfectionMortalityDuration = v, "bodyDamage.infectionMortalityDuration", "Infection mortality duration");
        recorder.Set(main.ReduceFakeInfection, false, v => main.ReduceFakeInfection = v, "bodyDamage.reduceFakeInfection", "Reducing fake infection");

        recorder.Set(main.ColdDamageStage, 0f, v => main.ColdDamageStage = v, "bodyDamage.coldDamageStage", "Cold damage stage");
        recorder.Set(main.CatchACold, 0f, v => main.CatchACold = v, "bodyDamage.catchACold", "Catching a cold");
        recorder.Set(main.HasACold, false, v => main.HasACold = v, "bodyDamage.hasACold", "Has a cold");
        recorder.Set(main.ColdStrength, 0f, v => main.ColdStrength = v, "bodyDamage.coldStrength", "Cold strength");
        recorder.Set(main.ColdReduction, 0f, v => main.ColdReduction = v, "bodyDamage.coldReduction", "Cold reduction");
        if (main.TimeToSneezeOrCough is not null)
        {
            recorder.Set(main.TimeToSneezeOrCough, -1, v => main.TimeToSneezeOrCough = v, "bodyDamage.timeToSneezeOrCough", "Time to sneeze/cough");
        }
        recorder.Set(main.PainReduction, 0f, v => main.PainReduction = v, "bodyDamage.painReduction", "Pain reduction");

        if (player.BodyDamage.Thermoregulator is { } thermo)
        {
            recorder.Set(thermo.ThermalDamage, 0f, v => thermo.ThermalDamage = v, "bodyDamage.thermoregulator.thermalDamage", "Thermal damage");
            recorder.Set(thermo.DamageCounter, 0f, v => thermo.DamageCounter = v, "bodyDamage.thermoregulator.damageCounter", "Thermal damage counter");
        }

        foreach ((string id, _) in HarmfulStats)
        {
            float target = StatsData.GetDefault(id);
            float before = player.Stats[id];
            if (!before.Equals(target))
            {
                player.Stats[id] = target;
                recorder.Changes.Add(new FieldChange($"stats.{id}", StatsData.GetLabel(id), before, target));
            }
        }

        if (resetSurvivalNeeds)
        {
            foreach (string id in SurvivalStats)
            {
                float target = StatsData.GetDefault(id);
                float before = player.Stats[id];
                if (!before.Equals(target))
                {
                    player.Stats[id] = target;
                    recorder.Changes.Add(new FieldChange($"stats.{id}", StatsData.GetLabel(id), before, target));
                }
            }
        }

        recorder.Set(player.OnFire, false, v => player.OnFire = v, "onFire", "On fire");
        recorder.Set(player.Flags.DeathDragDown, false, v => player.Flags.DeathDragDown = v, "flags.deathDragDown", "Death drag-down animation");

        if (player.Nutrition.Weight < 35f)
        {
            float before = player.Nutrition.Weight;
            player.Nutrition.Weight = 35f;
            recorder.Changes.Add(new FieldChange("nutrition.weight", "Weight (kg)", before, 35f));
        }
    }

    public static OperationResult RestoreFullHealth(PlayerBlob player)
    {
        var recorder = new ChangeRecorder();
        HealCommon(player, recorder, resetSurvivalNeeds: false);
        return new OperationResult(recorder.Changes);
    }

    public static OperationResult RevivePlayer(PlayerBlob player)
    {
        var recorder = new ChangeRecorder();
        HealCommon(player, recorder, resetSurvivalNeeds: true);

        if (player.Asleep)
        {
            recorder.Set(player.Asleep, false, v => player.Asleep = v, "asleep", "Asleep");
        }

        return new OperationResult(recorder.Changes);
    }

    public static bool IsDeadFromBlob(PlayerBlob player) =>
        BodyDamageData.CalculateOverallHealth(player.BodyDamage.Parts) <= 0.0;

    public static int CountInjuries(PlayerBlob player)
    {
        int count = 0;
        foreach (BodyPartData part in player.BodyDamage.Parts)
        {
            if (part.Health < 100f
                || part.Cut
                || part.Bitten
                || part.Scratched
                || part.Bleeding
                || part.DeepWounded
                || part.Infected
                || part.FakeInfected
                || part.InfectedWound
                || part.FractureTime > 0f
                || part.BurnTime > 0f
                || part.HaveGlass
                || part.HaveBullet)
            {
                count++;
            }
        }
        return count;
    }
}
