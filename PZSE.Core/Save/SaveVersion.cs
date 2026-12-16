namespace PZSE.Core.Save;

public enum SupportLevel
{
    Full,
    Partial,
    Unsupported
}

public sealed record VersionSupport(
    int Version,
    SupportLevel Level,
    string Message);

/// <summary>
/// Save/world version handling and version gates for player BLOBs.
/// </summary>
public static class SaveVersion
{
    public const int CurrentWorldVersion = 253;
    public const int MinSupportedWorldVersion = 219;
    public static readonly IReadOnlyList<int> FullySupportedWorldVersions = [249, 253];

    public static VersionSupport GetVersionSupport(int version)
    {
        if (FullySupportedWorldVersions.Contains(version))
        {
            return new VersionSupport(
                version,
                SupportLevel.Full,
                $"World version {version} matches the version this editor was derived from (build 42).");
        }

        if (version > CurrentWorldVersion)
        {
            return new VersionSupport(
                version,
                SupportLevel.Unsupported,
                $"World version {version} is newer than the newest version this editor understands " +
                $"({CurrentWorldVersion}). The layout may have changed; editing is disabled.");
        }

        if (version >= MinSupportedWorldVersion)
        {
            return new VersionSupport(
                version,
                SupportLevel.Partial,
                $"World version {version} is older than {CurrentWorldVersion}. Version-conditional " +
                $"fields are handled, but this combination has not been verified against a real save. " +
                $"Round-trip verification will decide whether editing is allowed.");
        }

        return new VersionSupport(
            version,
            SupportLevel.Unsupported,
            $"World version {version} is older than the minimum supported version " +
            $"({MinSupportedWorldVersion}). Editing is disabled.");
    }

    public static class Gates
    {
        public const int FishingCheat = 202;
        public const int VoiceType = 203;
        public const int SurvivorDescVoice = 208;
        public const int BrushToolAndFastMove = 217;
        public const int InventoryItemUsesWidened = 220;
        public const int TimeToSneezeOrCough = 222;
        public const int ReadPrintMedia = 222;
        public const int BodyPartHerbalFactors = 227;
        public const int CraftHistory = 228;
        public const int UnlimitedAmmoAndRecipes = 230;
        public const int PlayerCheats = 231;
        public const int AutoDrink = 239;
        public const int ThermoNodeInsulation = 241;
        public const int ThermoWetness = 243;
        public const int ThermoDuration = 249;
        public const int ExtraInfoFlagsAsPlayerCheats = 253;
    }
}
