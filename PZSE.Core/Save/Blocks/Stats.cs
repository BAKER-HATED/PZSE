using PZSE.Core.Binary;

namespace PZSE.Core.Save.Blocks;

public sealed record CharacterStatDef(
    string Id,
    string Label,
    float Min,
    float Max,
    float Default);

/// <summary>
/// <c>Stats</c> serialization: 24 consecutive <c>float32</c>s in <c>CharacterStat.ORDERED_STATS</c> order.
/// </summary>
public sealed class StatsData
{
    public static readonly IReadOnlyList<CharacterStatDef> OrderedStats =
    [
        new("Anger", "Anger", 0f, 1f, 0f),
        new("Boredom", "Boredom", 0f, 100f, 0f),
        new("Discomfort", "Discomfort", 0f, 100f, 0f),
        new("Endurance", "Endurance", 0f, 1f, 1f),
        new("Fatigue", "Fatigue", 0f, 1f, 0f),
        new("Fitness", "Fitness", -1f, 1f, 0f),
        new("FoodSickness", "Food Sickness", 0f, 100f, 0f),
        new("Hunger", "Hunger", 0f, 1f, 0f),
        new("Idleness", "Idleness", 0f, 1f, 0f),
        new("Intoxication", "Intoxication (drunk)", 0f, 100f, 0f),
        new("Morale", "Morale", 0f, 1f, 1f),
        new("NicotineWithdrawal", "Nicotine Withdrawal", 0f, 0.51f, 0f),
        new("Pain", "Pain", 0f, 100f, 0f),
        new("Panic", "Panic", 0f, 100f, 0f),
        new("Poison", "Poison", 0f, 100f, 0f),
        new("Sanity", "Sanity", 0f, 1f, 1f),
        new("Sickness", "Sickness", 0f, 1f, 0f),
        new("Stress", "Stress", 0f, 1f, 0f),
        new("Temperature", "Body Temperature", 20f, 40f, 37f),
        new("Thirst", "Thirst", 0f, 1f, 0f),
        new("Unhappiness", "Unhappiness", 0f, 100f, 0f),
        new("Wetness", "Wetness", 0f, 100f, 0f),
        new("ZombieFever", "Zombie Fever", 0f, 100f, 0f),
        new("ZombieInfection", "Zombie Infection", 0f, 100f, 0f)
    ];

    private static readonly Dictionary<string, CharacterStatDef> DefsById =
        OrderedStats.ToDictionary(s => s.Id, StringComparer.Ordinal);

    public Dictionary<string, float> Values { get; } = new(StringComparer.Ordinal);

    public float this[string id]
    {
        get => Values.TryGetValue(id, out float v) ? v : GetDefault(id);
        set => Values[id] = value;
    }

    public static string GetLabel(string id) =>
        DefsById.TryGetValue(id, out CharacterStatDef? def) ? def.Label : id;

    public static float GetDefault(string id) =>
        DefsById.TryGetValue(id, out CharacterStatDef? def) ? def.Default : 0f;

    public static StatsData Read(PlayerBlobReader reader)
    {
        var data = new StatsData();
        foreach (CharacterStatDef stat in OrderedStats)
        {
            data.Values[stat.Id] = reader.ReadSingle();
        }
        return data;
    }

    public static void Write(PlayerBlobWriter writer, StatsData stats)
    {
        const string src = "Stats.save / characters/Stats.java";
        foreach (CharacterStatDef stat in OrderedStats)
        {
            float value = stats.Values.TryGetValue(stat.Id, out float v) ? v : stat.Default;
            writer.Label(stat.Id, src).WriteSingle(value);
        }
    }
}
