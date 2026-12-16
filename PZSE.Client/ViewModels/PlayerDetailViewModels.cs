using System.Globalization;
using PZSE.Core.Save.Blocks;
using PZSE.Core.Save.Ops;
using PZSE.Core.Save.Session;

namespace PZSE.Client.ViewModels;

public sealed class PlayerSidebarItemViewModel(PlayerSession session, int index) : ViewModelBase
{
    public PlayerSession Session { get; } = session;
    public int Index { get; } = index;

    public string Name => Session.Record.Name ?? "(unnamed)";
    public string Meta =>
        $"{Session.Record.Username ?? Session.Record.Table.ToString()} · " +
        $"{Math.Round(Session.Record.X)}, {Math.Round(Session.Record.Y)}, {Math.Round(Session.Record.Z)}";

    public bool IsDead => Session.IsDeadEffective;
    public bool IsModified { get; private set; }
    public bool HasParseError => Session.ParseError is not null;

    public void Refresh(bool isModified)
    {
        IsModified = isModified;
        OnPropertyChanged(nameof(Name));
        OnPropertyChanged(nameof(Meta));
        OnPropertyChanged(nameof(IsDead));
        OnPropertyChanged(nameof(IsModified));
    }
}

public sealed class BodyPartRowViewModel(BodyPartData part, bool editable, Action onChanged) : ViewModelBase
{
    public BodyPartData Part { get; } = part;
    public bool Editable { get; } = editable;
    public string Label => BodyDamageData.GetPartLabel(Part.Type);

    public bool IsHurt =>
        Part.Health < 100f || Part.Bleeding || Part.Bitten || Part.Scratched || Part.Cut ||
        Part.DeepWounded || Part.Infected || Part.InfectedWound || Part.HaveGlass ||
        Part.HaveBullet || Part.Bandaged || Part.Stitched || Part.Splint ||
        Part.FractureTime > 0f || Part.BurnTime > 0f;

    public string HealthText
    {
        get => Part.Health.ToString("0.0", CultureInfo.InvariantCulture);
        set
        {
            if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed)
                || float.TryParse(value, NumberStyles.Float, CultureInfo.CurrentCulture, out parsed))
            {
                Part.Health = Math.Clamp(parsed, 0f, 100f);
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsHurt));
                onChanged();
            }
        }
    }

    public bool Bleeding { get => Part.Bleeding; set { if (Part.Bleeding != value) { Part.Bleeding = value; Notify(); } } }
    public bool Bitten { get => Part.Bitten; set { if (Part.Bitten != value) { Part.Bitten = value; Notify(); } } }
    public bool Scratched { get => Part.Scratched; set { if (Part.Scratched != value) { Part.Scratched = value; Notify(); } } }
    public bool Cut { get => Part.Cut; set { if (Part.Cut != value) { Part.Cut = value; Notify(); } } }
    public bool DeepWounded { get => Part.DeepWounded; set { if (Part.DeepWounded != value) { Part.DeepWounded = value; Notify(); } } }
    public bool Infected { get => Part.Infected; set { if (Part.Infected != value) { Part.Infected = value; Notify(); } } }

    public bool InfectedWound
    {
        get => Part.InfectedWound;
        set
        {
            if (Part.InfectedWound == value) return;
            Part.InfectedWound = value;
            Part.WoundInfectionLevel = value ? (Part.WoundInfectionLevel ?? 1f) : null;
            Notify();
        }
    }

    public bool HaveGlass { get => Part.HaveGlass; set { if (Part.HaveGlass != value) { Part.HaveGlass = value; Notify(); } } }
    public bool HaveBullet { get => Part.HaveBullet; set { if (Part.HaveBullet != value) { Part.HaveBullet = value; Notify(); } } }

    public bool Bandaged
    {
        get => Part.Bandaged;
        set
        {
            if (Part.Bandaged == value) return;
            Part.Bandaged = value;
            Part.BandageLife = value ? (Part.BandageLife ?? 100f) : null;
            Notify();
        }
    }

    public bool Stitched { get => Part.Stitched; set { if (Part.Stitched != value) { Part.Stitched = value; Notify(); } } }

    public bool Splint
    {
        get => Part.Splint;
        set
        {
            if (Part.Splint == value) return;
            Part.Splint = value;
            Part.SplintFactor = value ? (Part.SplintFactor ?? 1f) : null;
            Notify();
        }
    }

    public void RefreshAll()
    {
        OnPropertyChanged(string.Empty);
    }

    private void Notify()
    {
        OnPropertyChanged(string.Empty);
        onChanged();
    }
}

public sealed record ActiveTimerRowViewModel(
    string PartLabel,
    string Fracture,
    string Burn,
    string Bleeding,
    string DeepWound,
    string ExtraPain);

public sealed class StatFieldViewModel(StatsData stats, CharacterStatDef def, bool editable, Action onChanged) : ViewModelBase
{
    public string Label => def.Label;
    public string RangeHint => $"{def.Min.ToString(CultureInfo.InvariantCulture)} .. {def.Max.ToString(CultureInfo.InvariantCulture)}";
    public bool Editable { get; } = editable;

    public string ValueText
    {
        get => stats[def.Id].ToString("0.###", CultureInfo.InvariantCulture);
        set
        {
            if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed)
                || float.TryParse(value, NumberStyles.Float, CultureInfo.CurrentCulture, out parsed))
            {
                stats[def.Id] = Math.Clamp(parsed, def.Min, def.Max);
                OnPropertyChanged();
                onChanged();
            }
        }
    }

    public void Refresh() => OnPropertyChanged(nameof(ValueText));
}

public sealed class PerkRowViewModel(PerkLevelEntry perk, PerkXpEntry? xpEntry, bool editable, Action onChanged) : ViewModelBase
{
    public string Perk => perk.Perk;
    public bool Editable { get; } = editable;
    public bool CanEditXp => Editable && xpEntry is not null;

    public string LevelText
    {
        get => perk.Level.ToString(CultureInfo.InvariantCulture);
        set
        {
            if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
            {
                perk.Level = Math.Clamp(parsed, 0, 10);
                OnPropertyChanged();
                onChanged();
            }
        }
    }

    public string XpText
    {
        get => (xpEntry?.Xp ?? 0f).ToString("0.###", CultureInfo.InvariantCulture);
        set
        {
            if (xpEntry is not null &&
                (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed)
                 || float.TryParse(value, NumberStyles.Float, CultureInfo.CurrentCulture, out parsed)))
            {
                xpEntry.Xp = Math.Max(0f, parsed);
                OnPropertyChanged();
                onChanged();
            }
        }
    }
}

public sealed record InventoryItemRowViewModel(
    int Index,
    short RegistryId,
    int ItemId,
    int Bytes,
    string Condition,
    string Uses,
    string CustomName,
    string Equipped);

public sealed record ChangeItemViewModel(
    string Path,
    string BeforeText,
    string AfterText);

public sealed record ByteDiffRunViewModel(
    string OffsetHeader,
    string BeforeHex,
    string AfterHex);
