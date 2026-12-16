using System.Globalization;
using PZSE.Core.Save.Blocks;

namespace PZSE.Core.Save.Ops;

public sealed record ByteRunDiff(
    int Offset,
    int Length,
    byte[] Before,
    byte[] After);

public sealed record ByteDiffResult(
    bool Identical,
    int BeforeLength,
    int AfterLength,
    IReadOnlyList<ByteRunDiff> Runs,
    int ChangedBytes,
    bool Truncated);

/// <summary>
/// Semantic and byte-level diffing utilities.
/// </summary>
public static class DiffOps
{
    public static ByteDiffResult DiffBytes(
        byte[] before,
        byte[] after,
        int gap = 8,
        int maxRuns = 512)
    {
        int limit = Math.Min(before.Length, after.Length);
        var runs = new List<ByteRunDiff>();
        int changedBytes = 0;
        bool truncated = false;

        int runStart = -1;
        int lastDiff = -1;

        void Flush(int end)
        {
            if (runStart < 0) return;
            if (runs.Count >= maxRuns)
            {
                truncated = true;
                runStart = -1;
                return;
            }

            runs.Add(new ByteRunDiff(
                Offset: runStart,
                Length: end - runStart,
                Before: before.AsSpan(runStart, end - runStart).ToArray(),
                After: after.AsSpan(runStart, end - runStart).ToArray()));
            runStart = -1;
        }

        for (int i = 0; i < limit; i++)
        {
            if (before[i] != after[i])
            {
                changedBytes++;
                if (runStart < 0)
                {
                    runStart = i;
                }
                else if (i - lastDiff > gap)
                {
                    Flush(lastDiff + 1);
                    runStart = i;
                }

                lastDiff = i;
            }
        }

        Flush(lastDiff + 1);

        if (before.Length != after.Length && runs.Count < maxRuns)
        {
            int start = limit;
            runs.Add(new ByteRunDiff(
                Offset: start,
                Length: Math.Max(before.Length, after.Length) - start,
                Before: before.AsSpan(start).ToArray(),
                After: after.AsSpan(start).ToArray()));
        }

        return new ByteDiffResult(
            Identical: before.Length == after.Length && changedBytes == 0,
            BeforeLength: before.Length,
            AfterLength: after.Length,
            Runs: runs,
            ChangedBytes: changedBytes,
            Truncated: truncated);
    }

    private static void PushIfChanged<T>(
        List<FieldChange> changes,
        string path,
        string label,
        T before,
        T after)
    {
        if (EqualityComparer<T>.Default.Equals(before, after)) return;
        changes.Add(new FieldChange(path, label, before, after));
    }

    public static List<FieldChange> DiffPlayers(PlayerBlob before, PlayerBlob after)
    {
        var changes = new List<FieldChange>();

        /* Position */
        PushIfChanged(changes, "x", "X", before.MovingObject.X, after.MovingObject.X);
        PushIfChanged(changes, "y", "Y", before.MovingObject.Y, after.MovingObject.Y);
        PushIfChanged(changes, "z", "Z", before.MovingObject.Z, after.MovingObject.Z);
        PushIfChanged(changes, "direction", "Facing direction", before.MovingObject.Direction, after.MovingObject.Direction);

        /* Identity */
        if (before.Descriptor is not null && after.Descriptor is not null)
        {
            PushIfChanged(changes, "descriptor.forename", "Forename", before.Descriptor.Forename, after.Descriptor.Forename);
            PushIfChanged(changes, "descriptor.surname", "Surname", before.Descriptor.Surname, after.Descriptor.Surname);
            PushIfChanged(changes, "descriptor.female", "Gender", before.Descriptor.Female, after.Descriptor.Female);
            PushIfChanged(changes, "descriptor.profession", "Profession", before.Descriptor.Profession, after.Descriptor.Profession);
        }
        PushIfChanged(changes, "displayName", "Display name", before.DisplayName, after.DisplayName);

        /* Derived overall health */
        PushIfChanged(
            changes,
            "overallBodyHealth",
            "Overall health",
            BodyDamageData.CalculateOverallHealth(before.BodyDamage.Parts),
            BodyDamageData.CalculateOverallHealth(after.BodyDamage.Parts));

        /* Body parts */
        for (int i = 0; i < before.BodyDamage.Parts.Count && i < after.BodyDamage.Parts.Count; i++)
        {
            BodyPartData a = before.BodyDamage.Parts[i];
            BodyPartData b = after.BodyDamage.Parts[i];
            string label = BodyDamageData.GetPartLabel(a.Type);
            string P(string key) => $"bodyDamage.parts.{a.Type}.{key}";

            PushIfChanged(changes, P("cut"), $"{label} cut", a.Cut, b.Cut);
            PushIfChanged(changes, P("bitten"), $"{label} bitten", a.Bitten, b.Bitten);
            PushIfChanged(changes, P("scratched"), $"{label} scratched", a.Scratched, b.Scratched);
            PushIfChanged(changes, P("bandaged"), $"{label} bandaged", a.Bandaged, b.Bandaged);
            PushIfChanged(changes, P("bleeding"), $"{label} bleeding", a.Bleeding, b.Bleeding);
            PushIfChanged(changes, P("deepWounded"), $"{label} deepWounded", a.DeepWounded, b.DeepWounded);
            PushIfChanged(changes, P("fakeInfected"), $"{label} fakeInfected", a.FakeInfected, b.FakeInfected);
            PushIfChanged(changes, P("infected"), $"{label} infected", a.Infected, b.Infected);
            PushIfChanged(changes, P("health"), $"{label} health", a.Health, b.Health);
            PushIfChanged(changes, P("bandageLife"), $"{label} bandageLife", a.BandageLife, b.BandageLife);
            PushIfChanged(changes, P("infectedWound"), $"{label} infectedWound", a.InfectedWound, b.InfectedWound);
            PushIfChanged(changes, P("woundInfectionLevel"), $"{label} woundInfectionLevel", a.WoundInfectionLevel, b.WoundInfectionLevel);
            PushIfChanged(changes, P("cutTime"), $"{label} cutTime", a.CutTime, b.CutTime);
            PushIfChanged(changes, P("biteTime"), $"{label} biteTime", a.BiteTime, b.BiteTime);
            PushIfChanged(changes, P("scratchTime"), $"{label} scratchTime", a.ScratchTime, b.ScratchTime);
            PushIfChanged(changes, P("bleedingTime"), $"{label} bleedingTime", a.BleedingTime, b.BleedingTime);
            PushIfChanged(changes, P("alcoholLevel"), $"{label} alcoholLevel", a.AlcoholLevel, b.AlcoholLevel);
            PushIfChanged(changes, P("additionalPain"), $"{label} additionalPain", a.AdditionalPain, b.AdditionalPain);
            PushIfChanged(changes, P("deepWoundTime"), $"{label} deepWoundTime", a.DeepWoundTime, b.DeepWoundTime);
            PushIfChanged(changes, P("haveGlass"), $"{label} haveGlass", a.HaveGlass, b.HaveGlass);
            PushIfChanged(changes, P("getBandageXp"), $"{label} getBandageXp", a.GetBandageXp, b.GetBandageXp);
            PushIfChanged(changes, P("stitched"), $"{label} stitched", a.Stitched, b.Stitched);
            PushIfChanged(changes, P("stitchTime"), $"{label} stitchTime", a.StitchTime, b.StitchTime);
            PushIfChanged(changes, P("getStitchXp"), $"{label} getStitchXp", a.GetStitchXp, b.GetStitchXp);
            PushIfChanged(changes, P("getSplintXp"), $"{label} getSplintXp", a.GetSplintXp, b.GetSplintXp);
            PushIfChanged(changes, P("fractureTime"), $"{label} fractureTime", a.FractureTime, b.FractureTime);
            PushIfChanged(changes, P("splint"), $"{label} splint", a.Splint, b.Splint);
            PushIfChanged(changes, P("splintFactor"), $"{label} splintFactor", a.SplintFactor, b.SplintFactor);
            PushIfChanged(changes, P("haveBullet"), $"{label} haveBullet", a.HaveBullet, b.HaveBullet);
            PushIfChanged(changes, P("burnTime"), $"{label} burnTime", a.BurnTime, b.BurnTime);
            PushIfChanged(changes, P("needBurnWash"), $"{label} needBurnWash", a.NeedBurnWash, b.NeedBurnWash);
            PushIfChanged(changes, P("lastTimeBurnWash"), $"{label} lastTimeBurnWash", a.LastTimeBurnWash, b.LastTimeBurnWash);
            PushIfChanged(changes, P("splintItem"), $"{label} splintItem", a.SplintItem, b.SplintItem);
            PushIfChanged(changes, P("bandageType"), $"{label} bandageType", a.BandageType, b.BandageType);
            PushIfChanged(changes, P("cutTime2"), $"{label} cutTime2", a.CutTime2, b.CutTime2);
            PushIfChanged(changes, P("wetness"), $"{label} wetness", a.Wetness, b.Wetness);
            PushIfChanged(changes, P("stiffness"), $"{label} stiffness", a.Stiffness, b.Stiffness);
            PushIfChanged(changes, P("comfreyFactor"), $"{label} comfreyFactor", a.ComfreyFactor, b.ComfreyFactor);
            PushIfChanged(changes, P("garlicFactor"), $"{label} garlicFactor", a.GarlicFactor, b.GarlicFactor);
            PushIfChanged(changes, P("plantainFactor"), $"{label} plantainFactor", a.PlantainFactor, b.PlantainFactor);
        }

        /* BodyDamage main fields */
        BodyDamageMainFields ma = before.BodyDamage.Main;
        BodyDamageMainFields mb = after.BodyDamage.Main;
        PushIfChanged(changes, "bodyDamage.catchACold", "catchACold", ma.CatchACold, mb.CatchACold);
        PushIfChanged(changes, "bodyDamage.hasACold", "hasACold", ma.HasACold, mb.HasACold);
        PushIfChanged(changes, "bodyDamage.coldStrength", "coldStrength", ma.ColdStrength, mb.ColdStrength);
        PushIfChanged(changes, "bodyDamage.timeToSneezeOrCough", "timeToSneezeOrCough", ma.TimeToSneezeOrCough, mb.TimeToSneezeOrCough);
        PushIfChanged(changes, "bodyDamage.reduceFakeInfection", "reduceFakeInfection", ma.ReduceFakeInfection, mb.ReduceFakeInfection);
        PushIfChanged(changes, "bodyDamage.healthFromFoodTimer", "healthFromFoodTimer", ma.HealthFromFoodTimer, mb.HealthFromFoodTimer);
        PushIfChanged(changes, "bodyDamage.painReduction", "painReduction", ma.PainReduction, mb.PainReduction);
        PushIfChanged(changes, "bodyDamage.coldReduction", "coldReduction", ma.ColdReduction, mb.ColdReduction);
        PushIfChanged(changes, "bodyDamage.infectionTime", "infectionTime", ma.InfectionTime, mb.InfectionTime);
        PushIfChanged(changes, "bodyDamage.infectionMortalityDuration", "infectionMortalityDuration", ma.InfectionMortalityDuration, mb.InfectionMortalityDuration);
        PushIfChanged(changes, "bodyDamage.coldDamageStage", "coldDamageStage", ma.ColdDamageStage, mb.ColdDamageStage);

        if (before.BodyDamage.Thermoregulator is { } ta && after.BodyDamage.Thermoregulator is { } tb)
        {
            PushIfChanged(changes, "bodyDamage.thermoregulator.thermalDamage", "Thermal damage", ta.ThermalDamage, tb.ThermalDamage);
            PushIfChanged(changes, "bodyDamage.thermoregulator.damageCounter", "Thermal damage counter", ta.DamageCounter, tb.DamageCounter);
        }

        /* Stats */
        foreach (CharacterStatDef stat in StatsData.OrderedStats)
        {
            PushIfChanged(changes, $"stats.{stat.Id}", stat.Label, before.Stats[stat.Id], after.Stats[stat.Id]);
        }

        /* Character-level flags & misc */
        PushIfChanged(changes, "onFire", "On fire", before.OnFire, after.OnFire);
        PushIfChanged(changes, "asleep", "Asleep", before.Asleep, after.Asleep);
        PushIfChanged(changes, "hoursSurvived", "Hours survived", before.HoursSurvived, after.HoursSurvived);
        PushIfChanged(changes, "zombieKills", "Zombie kills", before.ZombieKills, after.ZombieKills);
        PushIfChanged(changes, "survivorKills", "Survivor kills", before.SurvivorKills, after.SurvivorKills);
        PushIfChanged(changes, "lastHourSleeped", "Last hour slept", before.LastHourSleeped, after.LastHourSleeped);
        PushIfChanged(changes, "extraInfoFlags", "Extra info flags", before.ExtraInfoFlags, after.ExtraInfoFlags);
        if (before.ExtraInfoCheats is not null && after.ExtraInfoCheats is not null
            && !before.ExtraInfoCheats.Cheats.SequenceEqual(after.ExtraInfoCheats.Cheats))
        {
            changes.Add(new FieldChange(
                "extraInfoCheats",
                "Extra info cheats",
                string.Join(",", before.ExtraInfoCheats.Cheats),
                string.Join(",", after.ExtraInfoCheats.Cheats)));
        }

        CharacterFlags fa = before.Flags;
        CharacterFlags fb = after.Flags;
        PushIfChanged(changes, "flags.unlimitedCarry", "unlimitedCarry", fa.UnlimitedCarry, fb.UnlimitedCarry);
        PushIfChanged(changes, "flags.buildCheat", "buildCheat", fa.BuildCheat, fb.BuildCheat);
        PushIfChanged(changes, "flags.healthCheat", "healthCheat", fa.HealthCheat, fb.HealthCheat);
        PushIfChanged(changes, "flags.mechanicsCheat", "mechanicsCheat", fa.MechanicsCheat, fb.MechanicsCheat);
        PushIfChanged(changes, "flags.movablesCheat", "movablesCheat", fa.MovablesCheat, fb.MovablesCheat);
        PushIfChanged(changes, "flags.farmingCheat", "farmingCheat", fa.FarmingCheat, fb.FarmingCheat);
        PushIfChanged(changes, "flags.fishingCheat", "fishingCheat", fa.FishingCheat, fb.FishingCheat);
        PushIfChanged(changes, "flags.canUseBrushTool", "canUseBrushTool", fa.CanUseBrushTool, fb.CanUseBrushTool);
        PushIfChanged(changes, "flags.fastMoveCheat", "fastMoveCheat", fa.FastMoveCheat, fb.FastMoveCheat);
        PushIfChanged(changes, "flags.timedActionInstantCheat", "timedActionInstantCheat", fa.TimedActionInstantCheat, fb.TimedActionInstantCheat);
        PushIfChanged(changes, "flags.unlimitedEndurance", "unlimitedEndurance", fa.UnlimitedEndurance, fb.UnlimitedEndurance);
        PushIfChanged(changes, "flags.unlimitedAmmo", "unlimitedAmmo", fa.UnlimitedAmmo, fb.UnlimitedAmmo);
        PushIfChanged(changes, "flags.knowAllRecipes", "knowAllRecipes", fa.KnowAllRecipes, fb.KnowAllRecipes);
        PushIfChanged(changes, "flags.sneaking", "sneaking", fa.Sneaking, fb.Sneaking);
        PushIfChanged(changes, "flags.deathDragDown", "deathDragDown", fa.DeathDragDown, fb.DeathDragDown);

        /* Nutrition */
        PushIfChanged(changes, "nutrition.calories", "calories", before.Nutrition.Calories, after.Nutrition.Calories);
        PushIfChanged(changes, "nutrition.proteins", "proteins", before.Nutrition.Proteins, after.Nutrition.Proteins);
        PushIfChanged(changes, "nutrition.lipids", "lipids", before.Nutrition.Lipids, after.Nutrition.Lipids);
        PushIfChanged(changes, "nutrition.carbohydrates", "carbohydrates", before.Nutrition.Carbohydrates, after.Nutrition.Carbohydrates);
        PushIfChanged(changes, "nutrition.weight", "weight", before.Nutrition.Weight, after.Nutrition.Weight);

        /* XP and skills */
        var beforeXp = before.Xp.XpMap.ToDictionary(p => p.Perk, StringComparer.Ordinal);
        foreach (PerkXpEntry perk in after.Xp.XpMap)
        {
            if (!beforeXp.TryGetValue(perk.Perk, out PerkXpEntry? prev))
            {
                changes.Add(new FieldChange($"xp.{perk.Perk}", $"{perk.Perk} XP", null, perk.Xp));
                continue;
            }
            PushIfChanged(changes, $"xp.{perk.Perk}", $"{perk.Perk} XP", prev.Xp, perk.Xp);
        }

        var beforeLevels = before.Xp.PerkLevels.ToDictionary(p => p.Perk, p => p.Level, StringComparer.Ordinal);
        foreach (PerkLevelEntry perk in after.Xp.PerkLevels)
        {
            int? prevLevel = beforeLevels.TryGetValue(perk.Perk, out int lvl) ? lvl : null;
            PushIfChanged(changes, $"perks.{perk.Perk}", $"{perk.Perk} level", prevLevel, perk.Level);
        }

        /* Traits */
        var beforeTraits = new HashSet<string>(before.Xp.Traits.Traits, StringComparer.Ordinal);
        var afterTraits = new HashSet<string>(after.Xp.Traits.Traits, StringComparer.Ordinal);
        foreach (string trait in afterTraits)
        {
            if (!beforeTraits.Contains(trait))
            {
                changes.Add(new FieldChange($"traits.{trait}", $"Trait {trait}", false, true));
            }
        }
        foreach (string trait in beforeTraits)
        {
            if (!afterTraits.Contains(trait))
            {
                changes.Add(new FieldChange($"traits.{trait}", $"Trait {trait}", true, false));
            }
        }

        return changes;
    }

    public static string FormatChangeValue(object? value) => value switch
    {
        null => "none",
        bool b => b ? "true" : "false",
        int i => i.ToString(CultureInfo.InvariantCulture),
        long l => l.ToString(CultureInfo.InvariantCulture),
        short s => s.ToString(CultureInfo.InvariantCulture),
        sbyte sb => sb.ToString(CultureInfo.InvariantCulture),
        byte by => by.ToString(CultureInfo.InvariantCulture),
        float f => FormatFloating(f),
        double d => FormatFloating(d),
        string str => str.Length == 0 ? "(empty)" : str,
        _ => value.ToString() ?? string.Empty
    };

    private static string FormatFloating(double value)
    {
        if (double.IsNaN(value) || double.IsInfinity(value)) return value.ToString(CultureInfo.InvariantCulture);
        if (Math.Abs(value - Math.Truncate(value)) < 1e-9) return Math.Truncate(value).ToString(CultureInfo.InvariantCulture);
        string formatted = value.ToString("0.###", CultureInfo.InvariantCulture);
        return formatted;
    }
}
