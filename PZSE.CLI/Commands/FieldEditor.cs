using System.Globalization;
using PZSE.Core.Save;
using PZSE.Core.Save.Blocks;
using PZSE.Core.Save.Session;

namespace PZSE.CLI.Commands;

public static class FieldEditor
{
    public static IReadOnlyList<(string Name, string Description)> SupportedFields { get; } =
    [
        ("forename", "Character forename (string)"),
        ("surname", "Character surname (string)"),
        ("displayName", "Multiplayer display name (string)"),
        ("profession", "Profession resource location, e.g. base:unemployed"),
        ("female", "Gender flag (true/false or male/female)"),
        ("x", "World X coordinate (float)"),
        ("y", "World Y coordinate (float)"),
        ("z", "World Z floor level (float)"),
        ("direction", "Facing direction IsoDirections ordinal (int)"),
        ("hoursSurvived", "Hours survived (double)"),
        ("zombieKills", "Zombie kills (int >= 0)"),
        ("survivorKills", "Survivor kills (int >= 0)"),
        ("lastHourSleeped", "Last hour slept (int)"),
        ("isDead", "SQL isDead column flag (true/false)"),
        ("onFire", "On fire flag (true/false)"),
        ("asleep", "Asleep flag (true/false)"),
        ("unlimitedCarry", "Unlimited carry weight cheat (true/false)"),
        ("unlimitedEndurance", "Unlimited endurance cheat (true/false)"),
        ("weight", "Body weight in kg (float)"),
        ("calories", "Calories (float)"),
        ("proteins", "Proteins (float)"),
        ("lipids", "Lipids (float)"),
        ("carbohydrates", "Carbohydrates (float)"),
        ("infectionTime", "Zombie infection start world-hour, -1 = none (float)"),
        ("infectionMortalityDuration", "Infection mortality duration, -1 = unset (float)"),
        ("coldDamageStage", "Cold damage stage, >= 1 kills on load (float)"),
        ("coldStrength", "Cold strength (float)"),
        ("painReduction", "Pain reduction (float)"),
        ("hasACold", "Has a cold flag (true/false)"),
        ("stat:<StatId>", "Any of the 24 CharacterStat values, e.g. stat:Hunger, stat:Pain"),
        ("part:<PartType>.health", "Body part health 0..100, e.g. part:Head.health"),
        ("perk:<PerkName>", "Existing perk level 0..10, e.g. perk:Carpentry"),
        ("xp:<PerkName>", "Existing perk XP value >= 0, e.g. xp:Carpentry")
    ];

    public static string SetField(PlayerSession session, string field, string value)
    {
        if (!session.IsEditable || session.Working is null)
        {
            throw new InvalidOperationException(
                $"Player '{session.Record.Name ?? session.Record.Id.ToString()}' cannot be edited " +
                $"(support: {session.VersionSupport.Level}, parseError: {session.ParseError?.Message ?? "none"}).");
        }

        PlayerBlob p = session.Working;
        string key = field.Trim();

        if (key.StartsWith("stat:", StringComparison.OrdinalIgnoreCase))
        {
            string statId = key["stat:".Length..];
            CharacterStatDef def = StatsData.OrderedStats
                .FirstOrDefault(s => string.Equals(s.Id, statId, StringComparison.OrdinalIgnoreCase))
                ?? throw new ArgumentException($"Unknown stat '{statId}'.");
            float v = Math.Clamp(ParseFloat(value), def.Min, def.Max);
            p.Stats[def.Id] = v;
            return $"stats.{def.Id} = {v.ToString("0.###", CultureInfo.InvariantCulture)}";
        }

        if (key.StartsWith("part:", StringComparison.OrdinalIgnoreCase))
        {
            string rest = key["part:".Length..];
            if (!rest.EndsWith(".health", StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("Only '.health' is supported for part:<PartType>.health.");
            }
            string partName = rest[..^".health".Length];
            if (!Enum.TryParse(partName, ignoreCase: true, out BodyPartType partType))
            {
                throw new ArgumentException($"Unknown body part '{partName}'.");
            }
            BodyPartData part = p.BodyDamage.Parts.First(x => x.Type == partType);
            float v = Math.Clamp(ParseFloat(value), 0f, 100f);
            part.Health = v;
            return $"bodyDamage.parts.{partType}.health = {v.ToString("0.0", CultureInfo.InvariantCulture)}";
        }

        if (key.StartsWith("perk:", StringComparison.OrdinalIgnoreCase))
        {
            string perkName = key["perk:".Length..];
            PerkLevelEntry entry = p.Xp.PerkLevels
                .FirstOrDefault(e => string.Equals(e.Perk, perkName, StringComparison.OrdinalIgnoreCase))
                ?? throw new InvalidOperationException($"Perk '{perkName}' is not present in this character's save.");
            int lvl = Math.Clamp(ParseInt(value), 0, 10);
            entry.Level = lvl;
            return $"perks.{entry.Perk} = {lvl}";
        }

        if (key.StartsWith("xp:", StringComparison.OrdinalIgnoreCase))
        {
            string perkName = key["xp:".Length..];
            PerkXpEntry entry = p.Xp.XpMap
                .FirstOrDefault(e => string.Equals(e.Perk, perkName, StringComparison.OrdinalIgnoreCase))
                ?? throw new InvalidOperationException($"XP entry for perk '{perkName}' is not present in this character's save.");
            float xp = Math.Max(0f, ParseFloat(value));
            entry.Xp = xp;
            return $"xp.{entry.Perk} = {xp.ToString("0.###", CultureInfo.InvariantCulture)}";
        }

        switch (key.ToLowerInvariant())
        {
            case "forename":
                EnsureDescriptor(p).Forename = value;
                return $"descriptor.forename = {value}";
            case "surname":
                EnsureDescriptor(p).Surname = value;
                return $"descriptor.surname = {value}";
            case "displayname":
                p.DisplayName = value;
                return $"displayName = {value}";
            case "profession":
                if (string.IsNullOrWhiteSpace(value))
                {
                    throw new ArgumentException("Profession must never be empty.");
                }
                EnsureDescriptor(p).Profession = value;
                return $"descriptor.profession = {value}";
            case "female":
            case "gender":
                bool female = ParseGender(value);
                EnsureDescriptor(p).Female = female;
                return $"descriptor.female = {female}";
            case "x":
                p.MovingObject.X = ParseFloat(value);
                return $"x = {p.MovingObject.X.ToString("0.###", CultureInfo.InvariantCulture)}";
            case "y":
                p.MovingObject.Y = ParseFloat(value);
                return $"y = {p.MovingObject.Y.ToString("0.###", CultureInfo.InvariantCulture)}";
            case "z":
                p.MovingObject.Z = ParseFloat(value);
                return $"z = {p.MovingObject.Z.ToString("0.###", CultureInfo.InvariantCulture)}";
            case "direction":
                p.MovingObject.Direction = ParseInt(value);
                return $"direction = {p.MovingObject.Direction}";
            case "hourssurvived":
                p.HoursSurvived = ParseDouble(value);
                return $"hoursSurvived = {p.HoursSurvived.ToString("0.###", CultureInfo.InvariantCulture)}";
            case "zombiekills":
                p.ZombieKills = Math.Max(0, ParseInt(value));
                return $"zombieKills = {p.ZombieKills}";
            case "survivorkills":
                p.SurvivorKills = Math.Max(0, ParseInt(value));
                return $"survivorKills = {p.SurvivorKills}";
            case "lasthoursleeped":
                p.LastHourSleeped = ParseInt(value);
                return $"lastHourSleeped = {p.LastHourSleeped}";
            case "isdead":
                session.IsDead = ParseBool(value);
                return $"database.isDead = {session.IsDead}";
            case "onfire":
                p.OnFire = ParseBool(value);
                return $"onFire = {p.OnFire}";
            case "asleep":
                p.Asleep = ParseBool(value);
                return $"asleep = {p.Asleep}";
            case "unlimitedcarry":
                p.Flags.UnlimitedCarry = ParseBool(value);
                return $"flags.unlimitedCarry = {p.Flags.UnlimitedCarry}";
            case "unlimitedendurance":
                p.Flags.UnlimitedEndurance = ParseBool(value);
                return $"flags.unlimitedEndurance = {p.Flags.UnlimitedEndurance}";
            case "weight":
                p.Nutrition.Weight = ParseFloat(value);
                return $"nutrition.weight = {p.Nutrition.Weight.ToString("0.###", CultureInfo.InvariantCulture)}";
            case "calories":
                p.Nutrition.Calories = ParseFloat(value);
                return $"nutrition.calories = {p.Nutrition.Calories.ToString("0.###", CultureInfo.InvariantCulture)}";
            case "proteins":
                p.Nutrition.Proteins = ParseFloat(value);
                return $"nutrition.proteins = {p.Nutrition.Proteins.ToString("0.###", CultureInfo.InvariantCulture)}";
            case "lipids":
                p.Nutrition.Lipids = ParseFloat(value);
                return $"nutrition.lipids = {p.Nutrition.Lipids.ToString("0.###", CultureInfo.InvariantCulture)}";
            case "carbohydrates":
                p.Nutrition.Carbohydrates = ParseFloat(value);
                return $"nutrition.carbohydrates = {p.Nutrition.Carbohydrates.ToString("0.###", CultureInfo.InvariantCulture)}";
            case "infectiontime":
                p.BodyDamage.Main.InfectionTime = ParseFloat(value);
                return $"bodyDamage.infectionTime = {p.BodyDamage.Main.InfectionTime.ToString("0.###", CultureInfo.InvariantCulture)}";
            case "infectionmortalityduration":
                p.BodyDamage.Main.InfectionMortalityDuration = ParseFloat(value);
                return $"bodyDamage.infectionMortalityDuration = {p.BodyDamage.Main.InfectionMortalityDuration.ToString("0.###", CultureInfo.InvariantCulture)}";
            case "colddamagestage":
                p.BodyDamage.Main.ColdDamageStage = ParseFloat(value);
                return $"bodyDamage.coldDamageStage = {p.BodyDamage.Main.ColdDamageStage.ToString("0.###", CultureInfo.InvariantCulture)}";
            case "coldstrength":
                p.BodyDamage.Main.ColdStrength = ParseFloat(value);
                return $"bodyDamage.coldStrength = {p.BodyDamage.Main.ColdStrength.ToString("0.###", CultureInfo.InvariantCulture)}";
            case "painreduction":
                p.BodyDamage.Main.PainReduction = ParseFloat(value);
                return $"bodyDamage.painReduction = {p.BodyDamage.Main.PainReduction.ToString("0.###", CultureInfo.InvariantCulture)}";
            case "hasacold":
                p.BodyDamage.Main.HasACold = ParseBool(value);
                return $"bodyDamage.hasACold = {p.BodyDamage.Main.HasACold}";
            default:
                throw new ArgumentException($"Unknown field '{field}'. Run 'help set' to see supported fields.");
        }
    }

    private static SurvivorDescData EnsureDescriptor(PlayerBlob player) =>
        player.Descriptor ?? throw new InvalidOperationException("Character has no SurvivorDesc descriptor.");

    private static bool ParseBool(string value) => value.Trim().ToLowerInvariant() switch
    {
        "true" or "1" or "yes" or "on" => true,
        "false" or "0" or "no" or "off" => false,
        _ => throw new ArgumentException($"Invalid boolean value '{value}'. Use true/false.")
    };

    private static bool ParseGender(string value) => value.Trim().ToLowerInvariant() switch
    {
        "female" or "f" or "true" or "1" => true,
        "male" or "m" or "false" or "0" => false,
        _ => throw new ArgumentException($"Invalid gender '{value}'. Use male/female or true/false.")
    };

    private static int ParseInt(string value) =>
        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int v)
            ? v
            : throw new ArgumentException($"Invalid integer '{value}'.");

    private static float ParseFloat(string value) =>
        float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float v)
            ? v
            : throw new ArgumentException($"Invalid float '{value}'.");

    private static double ParseDouble(string value) =>
        double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double v)
            ? v
            : throw new ArgumentException($"Invalid number '{value}'.");
}
