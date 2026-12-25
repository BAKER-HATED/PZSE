using System.Globalization;
using PZSE.Core.Save;
using PZSE.Core.Save.Blocks;
using PZSE.Core.Save.Ops;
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

    public static IReadOnlyList<FieldChange> Revive(PlayerSession session)
    {
        PlayerBlob blob = EnsureEditable(session);
        bool wasDead = session.IsDead;
        OperationResult res = HealthOps.RevivePlayer(blob);
        session.IsDead = false;
        List<FieldChange> changes = [.. res.Changes];

        if (wasDead)
        {
            changes.Add(new FieldChange("database.isDead", "Marked dead (SQL column)", true, false));
        }

        return changes;
    }

    public static IReadOnlyList<FieldChange> Heal(PlayerSession session)
    {
        PlayerBlob p = EnsureEditable(session);
        return HealthOps.RestoreFullHealth(p).Changes;
    }

    public static IReadOnlyList<FieldChange> Teleport(PlayerSession session, float x, float y, float? z)
    {
        PlayerBlob p = EnsureEditable(session);
        float beforeX = p.MovingObject.X;
        float beforeY = p.MovingObject.Y;
        float beforeZ = p.MovingObject.Z;

        p.MovingObject.X = x;
        p.MovingObject.Y = y;
        if (z.HasValue) p.MovingObject.Z = z.Value;

        List<FieldChange> changes =
        [
            new("x", "X", beforeX, p.MovingObject.X),
            new("y", "Y", beforeY, p.MovingObject.Y)
        ];
        if (z.HasValue)
        {
            changes.Add(new FieldChange("z", "Z", beforeZ, p.MovingObject.Z));
        }
        return changes;
    }

    public static FieldChange SetField(PlayerSession session, string field, string value)
    {
        PlayerBlob p = EnsureEditable(session);
        string key = field.Trim();

        if (key.StartsWith("stat:", StringComparison.OrdinalIgnoreCase))
        {
            string statId = key["stat:".Length..];
            CharacterStatDef def = StatsData.OrderedStats
                .FirstOrDefault(s => string.Equals(s.Id, statId, StringComparison.OrdinalIgnoreCase))
                ?? throw new ArgumentException($"Unknown stat '{statId}'.");
            float v = Math.Clamp(ParseFloat(value), def.Min, def.Max);
            return Apply(p.Stats[def.Id], v, val => p.Stats[def.Id] = val, $"stats.{def.Id}", def.Label);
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
            return Apply(part.Health, v, val => part.Health = val, $"bodyDamage.parts.{partType}.health", $"{BodyDamageData.GetPartLabel(partType)} health");
        }

        if (key.StartsWith("perk:", StringComparison.OrdinalIgnoreCase))
        {
            string perkName = key["perk:".Length..];
            PerkLevelEntry entry = p.Xp.PerkLevels
                .FirstOrDefault(e => string.Equals(e.Perk, perkName, StringComparison.OrdinalIgnoreCase))
                ?? throw new InvalidOperationException($"Perk '{perkName}' is not present in this character's save.");
            int lvl = Math.Clamp(ParseInt(value), 0, 10);
            return Apply(entry.Level, lvl, val => entry.Level = val, $"perks.{entry.Perk}", $"{entry.Perk} level");
        }

        if (key.StartsWith("xp:", StringComparison.OrdinalIgnoreCase))
        {
            string perkName = key["xp:".Length..];
            PerkXpEntry entry = p.Xp.XpMap
                .FirstOrDefault(e => string.Equals(e.Perk, perkName, StringComparison.OrdinalIgnoreCase))
                ?? throw new InvalidOperationException($"XP entry for perk '{perkName}' is not present in this character's save.");
            float xp = Math.Max(0f, ParseFloat(value));
            return Apply(entry.Xp, xp, val => entry.Xp = val, $"xp.{entry.Perk}", $"{entry.Perk} XP");
        }

        switch (key.ToLowerInvariant())
        {
            case "forename":
                SurvivorDescData descForename = EnsureDescriptor(p);
                return Apply(descForename.Forename, value, val => descForename.Forename = val, "descriptor.forename", "Forename");
            case "surname":
                SurvivorDescData descSurname = EnsureDescriptor(p);
                return Apply(descSurname.Surname, value, val => descSurname.Surname = val, "descriptor.surname", "Surname");
            case "displayname":
                return Apply(p.DisplayName, value, val => p.DisplayName = val, "displayName", "Display name");
            case "profession":
                if (string.IsNullOrWhiteSpace(value))
                {
                    throw new ArgumentException("Profession must never be empty.");
                }
                SurvivorDescData descProf = EnsureDescriptor(p);
                return Apply(descProf.Profession, value, val => descProf.Profession = val, "descriptor.profession", "Profession");
            case "female":
            case "gender":
                SurvivorDescData descGender = EnsureDescriptor(p);
                return Apply(descGender.Female, ParseGender(value), val => descGender.Female = val, "descriptor.female", "Gender");
            case "x":
                return Apply(p.MovingObject.X, ParseFloat(value), val => p.MovingObject.X = val, "x", "X");
            case "y":
                return Apply(p.MovingObject.Y, ParseFloat(value), val => p.MovingObject.Y = val, "y", "Y");
            case "z":
                return Apply(p.MovingObject.Z, ParseFloat(value), val => p.MovingObject.Z = val, "z", "Z");
            case "direction":
                return Apply(p.MovingObject.Direction, ParseInt(value), val => p.MovingObject.Direction = val, "direction", "Facing direction");
            case "hourssurvived":
                return Apply(p.HoursSurvived, ParseDouble(value), val => p.HoursSurvived = val, "hoursSurvived", "Hours survived");
            case "zombiekills":
                return Apply(p.ZombieKills, Math.Max(0, ParseInt(value)), val => p.ZombieKills = val, "zombieKills", "Zombie kills");
            case "survivorkills":
                return Apply(p.SurvivorKills, Math.Max(0, ParseInt(value)), val => p.SurvivorKills = val, "survivorKills", "Survivor kills");
            case "lasthoursleeped":
                return Apply(p.LastHourSleeped, ParseInt(value), val => p.LastHourSleeped = val, "lastHourSleeped", "Last hour slept");
            case "isdead":
                return Apply(session.IsDead, ParseBool(value), val => session.IsDead = val, "database.isDead", "Marked dead (SQL column)");
            case "onfire":
                return Apply(p.OnFire, ParseBool(value), val => p.OnFire = val, "onFire", "On fire");
            case "asleep":
                return Apply(p.Asleep, ParseBool(value), val => p.Asleep = val, "asleep", "Asleep");
            case "unlimitedcarry":
                return Apply(p.Flags.UnlimitedCarry, ParseBool(value), val => p.Flags.UnlimitedCarry = val, "flags.unlimitedCarry", "Unlimited carry");
            case "unlimitedendurance":
                return Apply(p.Flags.UnlimitedEndurance, ParseBool(value), val => p.Flags.UnlimitedEndurance = val, "flags.unlimitedEndurance", "Unlimited endurance");
            case "weight":
                return Apply(p.Nutrition.Weight, ParseFloat(value), val => p.Nutrition.Weight = val, "nutrition.weight", "Weight");
            case "calories":
                return Apply(p.Nutrition.Calories, ParseFloat(value), val => p.Nutrition.Calories = val, "nutrition.calories", "Calories");
            case "proteins":
                return Apply(p.Nutrition.Proteins, ParseFloat(value), val => p.Nutrition.Proteins = val, "nutrition.proteins", "Proteins");
            case "lipids":
                return Apply(p.Nutrition.Lipids, ParseFloat(value), val => p.Nutrition.Lipids = val, "nutrition.lipids", "Lipids");
            case "carbohydrates":
                return Apply(p.Nutrition.Carbohydrates, ParseFloat(value), val => p.Nutrition.Carbohydrates = val, "nutrition.carbohydrates", "Carbohydrates");
            case "infectiontime":
                return Apply(p.BodyDamage.Main.InfectionTime, ParseFloat(value), val => p.BodyDamage.Main.InfectionTime = val, "bodyDamage.infectionTime", "Infection start time");
            case "infectionmortalityduration":
                return Apply(p.BodyDamage.Main.InfectionMortalityDuration, ParseFloat(value), val => p.BodyDamage.Main.InfectionMortalityDuration = val, "bodyDamage.infectionMortalityDuration", "Infection mortality duration");
            case "colddamagestage":
                return Apply(p.BodyDamage.Main.ColdDamageStage, ParseFloat(value), val => p.BodyDamage.Main.ColdDamageStage = val, "bodyDamage.coldDamageStage", "Cold damage stage");
            case "coldstrength":
                return Apply(p.BodyDamage.Main.ColdStrength, ParseFloat(value), val => p.BodyDamage.Main.ColdStrength = val, "bodyDamage.coldStrength", "Cold strength");
            case "painreduction":
                return Apply(p.BodyDamage.Main.PainReduction, ParseFloat(value), val => p.BodyDamage.Main.PainReduction = val, "bodyDamage.painReduction", "Pain reduction");
            case "hasacold":
                return Apply(p.BodyDamage.Main.HasACold, ParseBool(value), val => p.BodyDamage.Main.HasACold = val, "bodyDamage.hasACold", "Has a cold");
            default:
                throw new ArgumentException($"Unknown field '{field}'. Run 'help set' to see supported fields.");
        }
    }

    private static FieldChange Apply<T>(T before, T after, Action<T> setter, string path, string label)
    {
        setter(after);
        return new FieldChange(path, label, before, after);
    }

    private static PlayerBlob EnsureEditable(PlayerSession session)
    {
        if (!session.IsEditable || session.Working is null)
        {
            throw new InvalidOperationException(
                $"Player '{session.Record.Name ?? session.Record.Id.ToString()}' cannot be edited " +
                $"(support: {session.VersionSupport.Level}, parseError: {session.ParseError?.Message ?? "none"}).");
        }
        return session.Working;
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
