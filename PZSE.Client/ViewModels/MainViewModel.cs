using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using PZSE.Core.Save;
using PZSE.Core.Save.Blocks;
using PZSE.Core.Save.Ops;
using PZSE.Core.Save.Session;
using PZSE.Core.Trace;

namespace PZSE.Client.ViewModels;

public sealed class MainViewModel : ViewModelBase, IDisposable
{
    private readonly EditorState _state = new();

    private bool _isOpen;
    private string? _openError;
    private string? _toastMessage;
    private bool _toastIsError;
    private PlayerSidebarItemViewModel? _selectedPlayerItem;
    private int _selectedTabIndex;

    // Raw BLOB state
    private string _blobOriginalSizeText = string.Empty;
    private string _blobCurrentSizeText = string.Empty;
    private string _blobWorldVersionText = string.Empty;
    private string _blobSupportLevelText = string.Empty;
    private string _blobChangedBytesText = string.Empty;
    private string _blobRoundTripText = string.Empty;
    private string _byteDiffSummary = string.Empty;
    private bool _isByteDiffIdentical = true;
    private TraceNode? _currentTrace;
    private byte[] _currentRawBytes = [];
    private IReadOnlySet<int> _highlightOffsets = new HashSet<int>();

    public event Action? RawBlobUpdated;

    public ObservableCollection<PlayerSidebarItemViewModel> Players { get; } = [];
    public ObservableCollection<BodyPartRowViewModel> BodyParts { get; } = [];
    public ObservableCollection<ActiveTimerRowViewModel> ActiveTimers { get; } = [];
    public ObservableCollection<StatFieldViewModel> Stats { get; } = [];
    public ObservableCollection<PerkRowViewModel> Perks { get; } = [];
    public ObservableCollection<string> Traits { get; } = [];
    public ObservableCollection<InventoryItemRowViewModel> InventoryItems { get; } = [];
    public ObservableCollection<ChangeItemViewModel> Changes { get; } = [];
    public ObservableCollection<ByteDiffRunViewModel> ByteDiffRuns { get; } = [];

    public bool IsOpen
    {
        get => _isOpen;
        private set
        {
            if (SetField(ref _isOpen, value))
            {
                OnPropertyChanged(nameof(IsClosed));
            }
        }
    }

    public bool IsClosed => !IsOpen;

    public string? OpenError
    {
        get => _openError;
        set
        {
            if (SetField(ref _openError, value))
            {
                OnPropertyChanged(nameof(HasOpenError));
            }
        }
    }

    public bool HasOpenError => !string.IsNullOrEmpty(OpenError);

    public string? ToastMessage
    {
        get => _toastMessage;
        private set
        {
            if (SetField(ref _toastMessage, value))
            {
                OnPropertyChanged(nameof(HasToast));
            }
        }
    }

    public bool HasToast => !string.IsNullOrEmpty(ToastMessage);

    public bool ToastIsError
    {
        get => _toastIsError;
        private set => SetField(ref _toastIsError, value);
    }

    public PlayerSidebarItemViewModel? SelectedPlayerItem
    {
        get => _selectedPlayerItem;
        set
        {
            if (SetField(ref _selectedPlayerItem, value))
            {
                _state.SelectedIndex = value?.Index ?? 0;
                LoadSelectedPlayer();
            }
        }
    }

    public int SelectedTabIndex
    {
        get => _selectedTabIndex;
        set
        {
            if (SetField(ref _selectedTabIndex, value) && value == 5)
            {
                RefreshRawBlob();
            }
        }
    }

    public PlayerSession? CurrentSession => _state.Selected;
    private PlayerBlob? CurrentPlayer => CurrentSession?.Working;

    public bool HasSession => CurrentSession is not null;
    public bool IsEditable => CurrentSession?.IsEditable ?? false;
    public bool HasDescriptor => CurrentPlayer?.Descriptor is not null;
    public bool HasNoDescriptor => CurrentPlayer is not null && CurrentPlayer.Descriptor is null;
    public bool HasVehicle => CurrentPlayer?.Vehicle is not null;
    public bool HasThermoregulator => CurrentPlayer?.BodyDamage.Thermoregulator is not null;
    public bool HasActiveTimers => ActiveTimers.Count > 0;
    public bool HasNoTraits => Traits.Count == 0;
    public bool HasNoChanges => Changes.Count == 0;
    public bool CanResetPlayer => Changes.Count > 0;
    public int ModifiedCount => _state.ModifiedCount;
    public string ModifiedSummaryText => ModifiedCount > 0 ? $"{ModifiedCount} player(s) modified" : string.Empty;

    /* --- Database sidebar metadata --- */
    public string DbFileName => _state.FileName;
    public string DbSizeText => FormatBytes(_state.FileSize);
    public string DbPlayerCountText => _state.Sessions.Count.ToString(CultureInfo.InvariantCulture);
    public string DbModifiedCountText => ModifiedCount.ToString(CultureInfo.InvariantCulture);
    public string DbWorldName => _state.Sessions.FirstOrDefault()?.Record.World ?? "(local)";
    public string DbWorldVersion => _state.Sessions.FirstOrDefault()?.Record.WorldVersion.ToString(CultureInfo.InvariantCulture) ?? "-";

    /* --- Player header & warnings --- */
    public string HeaderName => CurrentSession?.Record.Name ?? "(unnamed)";
    public bool HeaderIsDead => CurrentSession?.IsDeadEffective ?? false;
    public string HeaderMeta
    {
        get
        {
            if (CurrentSession is null) return string.Empty;
            PlayerRecord r = CurrentSession.Record;
            return $"{r.Table.ToSqlName()} row #{r.Id}"
                + (string.IsNullOrEmpty(r.Username) ? string.Empty : $" · {r.Username}")
                + (string.IsNullOrEmpty(r.SteamId) ? string.Empty : $" · Steam {r.SteamId}")
                + $" · world version {r.WorldVersion}"
                + $" · BLOB {CurrentSession.OriginalBlob.Length} bytes";
        }
    }

    public bool HasVersionWarning => CurrentSession is not null && CurrentSession.VersionSupport.Level != SupportLevel.Full;
    public bool IsVersionUnsupported => CurrentSession?.VersionSupport.Level == SupportLevel.Unsupported;
    public string VersionWarningText => CurrentSession is null
        ? string.Empty
        : $"World version {CurrentSession.VersionSupport.Version}: {CurrentSession.VersionSupport.Message}";

    public bool HasParseError => CurrentSession?.ParseError is not null;
    public string ParseErrorText => CurrentSession?.ParseError is null
        ? string.Empty
        : "This character's BLOB could not be decoded, so editing is disabled and its bytes will be written back unchanged.\n\n"
          + CurrentSession.ParseError.Message;

    /* --- General tab --- */
    public string Forename
    {
        get => CurrentPlayer?.Descriptor?.Forename ?? "(no descriptor)";
        set { if (CurrentPlayer?.Descriptor is { } d && d.Forename != value) { d.Forename = value; OnModelEdited(); } }
    }

    public string Surname
    {
        get => CurrentPlayer?.Descriptor?.Surname ?? string.Empty;
        set { if (CurrentPlayer?.Descriptor is { } d && d.Surname != value) { d.Surname = value; OnModelEdited(); } }
    }

    public string DisplayName
    {
        get => CurrentPlayer?.DisplayName ?? string.Empty;
        set { if (CurrentPlayer is { } p && p.DisplayName != value) { p.DisplayName = value; OnModelEdited(); } }
    }

    public string AccountUsername => CurrentSession?.Record.Username ?? "(local save)";
    public string SteamId => CurrentSession?.Record.SteamId ?? "-";
    public string RowLabel => CurrentSession is null ? "-" : $"{CurrentSession.Record.Table.ToSqlName()} #{CurrentSession.Record.Id}";

    public int GenderIndex
    {
        get => CurrentPlayer?.Descriptor?.Female == true ? 1 : 0;
        set
        {
            if (CurrentPlayer?.Descriptor is { } d)
            {
                bool female = value == 1;
                if (d.Female != female) { d.Female = female; OnModelEdited(); }
            }
        }
    }

    public string Profession
    {
        get => CurrentPlayer?.Descriptor?.Profession ?? string.Empty;
        set { if (CurrentPlayer?.Descriptor is { } d && d.Profession != value) { d.Profession = value; OnModelEdited(); } }
    }

    public string TorsoModel => CurrentPlayer?.Descriptor?.Torso ?? "-";
    public string HairModel => CurrentPlayer?.Visual.HairModel ?? "(default)";
    public string BeardModel => CurrentPlayer?.Visual.BeardModel ?? "(none)";
    public string SkinTexture => CurrentPlayer?.Visual.SkinTextureName ?? "(default)";

    public bool IsDeadSql
    {
        get => CurrentSession?.IsDead ?? false;
        set { if (CurrentSession is { } s && s.IsDead != value) { s.IsDead = value; OnModelEdited(); } }
    }

    public bool OnFire
    {
        get => CurrentPlayer?.OnFire ?? false;
        set { if (CurrentPlayer is { } p && p.OnFire != value) { p.OnFire = value; OnModelEdited(); } }
    }

    public bool Asleep
    {
        get => CurrentPlayer?.Asleep ?? false;
        set { if (CurrentPlayer is { } p && p.Asleep != value) { p.Asleep = value; OnModelEdited(); } }
    }

    public bool UnlimitedEndurance
    {
        get => CurrentPlayer?.Flags.UnlimitedEndurance ?? false;
        set { if (CurrentPlayer is { } p && p.Flags.UnlimitedEndurance != value) { p.Flags.UnlimitedEndurance = value; OnModelEdited(); } }
    }

    public bool UnlimitedCarry
    {
        get => CurrentPlayer?.Flags.UnlimitedCarry ?? false;
        set { if (CurrentPlayer is { } p && p.Flags.UnlimitedCarry != value) { p.Flags.UnlimitedCarry = value; OnModelEdited(); } }
    }

    public string HoursSurvivedText
    {
        get => CurrentPlayer?.HoursSurvived.ToString("0.###", CultureInfo.InvariantCulture) ?? "0";
        set
        {
            if (CurrentPlayer is { } p && TryParseDouble(value, out double parsed))
            {
                p.HoursSurvived = parsed;
                OnModelEdited();
            }
        }
    }

    public string ZombieKillsText
    {
        get => CurrentPlayer?.ZombieKills.ToString(CultureInfo.InvariantCulture) ?? "0";
        set
        {
            if (CurrentPlayer is { } p && int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
            {
                p.ZombieKills = Math.Max(0, parsed);
                OnModelEdited();
            }
        }
    }

    public string SurvivorKillsText
    {
        get => CurrentPlayer?.SurvivorKills.ToString(CultureInfo.InvariantCulture) ?? "0";
        set
        {
            if (CurrentPlayer is { } p && int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
            {
                p.SurvivorKills = Math.Max(0, parsed);
                OnModelEdited();
            }
        }
    }

    public string LastHourSleepedText
    {
        get => CurrentPlayer?.LastHourSleeped.ToString(CultureInfo.InvariantCulture) ?? "0";
        set
        {
            if (CurrentPlayer is { } p && int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
            {
                p.LastHourSleeped = parsed;
                OnModelEdited();
            }
        }
    }

    /* --- Health tab --- */
    public double OverallHealth => CurrentPlayer is null ? 0 : BodyDamageData.CalculateOverallHealth(CurrentPlayer.BodyDamage.Parts);
    public string OverallHealthText => $"{OverallHealth:0.0} / 100";
    public bool IsHealthLow => OverallHealth <= 0;
    public bool IsHealthMid => OverallHealth > 0 && OverallHealth < 50;
    public string HealthNoteText => CurrentPlayer is null
        ? string.Empty
        : "Overall health is not stored in the file. BodyDamage.calculateOverallHealth recomputes it after loading as 100 minus the sum of each body part's damage times its part modifier, so editing part health below is what actually changes it. "
          + $"{HealthOps.CountInjuries(CurrentPlayer)} body part(s) currently injured.";

    public string InfectionTimeText
    {
        get => CurrentPlayer?.BodyDamage.Main.InfectionTime.ToString("0.###", CultureInfo.InvariantCulture) ?? "-1";
        set { if (CurrentPlayer is { } p && TryParseFloat(value, out float v)) { p.BodyDamage.Main.InfectionTime = v; OnModelEdited(); } }
    }

    public string InfectionMortalityDurationText
    {
        get => CurrentPlayer?.BodyDamage.Main.InfectionMortalityDuration.ToString("0.###", CultureInfo.InvariantCulture) ?? "-1";
        set { if (CurrentPlayer is { } p && TryParseFloat(value, out float v)) { p.BodyDamage.Main.InfectionMortalityDuration = v; OnModelEdited(); } }
    }

    public string ColdDamageStageText
    {
        get => CurrentPlayer?.BodyDamage.Main.ColdDamageStage.ToString("0.###", CultureInfo.InvariantCulture) ?? "0";
        set { if (CurrentPlayer is { } p && TryParseFloat(value, out float v)) { p.BodyDamage.Main.ColdDamageStage = v; OnModelEdited(); } }
    }

    public string ColdStrengthText
    {
        get => CurrentPlayer?.BodyDamage.Main.ColdStrength.ToString("0.###", CultureInfo.InvariantCulture) ?? "0";
        set { if (CurrentPlayer is { } p && TryParseFloat(value, out float v)) { p.BodyDamage.Main.ColdStrength = v; OnModelEdited(); } }
    }

    public string PainReductionText
    {
        get => CurrentPlayer?.BodyDamage.Main.PainReduction.ToString("0.###", CultureInfo.InvariantCulture) ?? "0";
        set { if (CurrentPlayer is { } p && TryParseFloat(value, out float v)) { p.BodyDamage.Main.PainReduction = v; OnModelEdited(); } }
    }

    public bool HasACold
    {
        get => CurrentPlayer?.BodyDamage.Main.HasACold ?? false;
        set { if (CurrentPlayer is { } p && p.BodyDamage.Main.HasACold != value) { p.BodyDamage.Main.HasACold = value; OnModelEdited(); } }
    }

    public string ThermalDamageText
    {
        get => CurrentPlayer?.BodyDamage.Thermoregulator?.ThermalDamage.ToString("0.###", CultureInfo.InvariantCulture) ?? "0";
        set
        {
            if (CurrentPlayer?.BodyDamage.Thermoregulator is { } t && TryParseFloat(value, out float v))
            {
                t.ThermalDamage = v;
                OnModelEdited();
            }
        }
    }

    /* --- Position tab --- */
    public string PosXText
    {
        get => CurrentPlayer?.MovingObject.X.ToString("0.###", CultureInfo.InvariantCulture) ?? "0";
        set
        {
            if (CurrentPlayer is { } p && TryParseFloat(value, out float v))
            {
                p.MovingObject.X = v;
                OnPropertyChanged(nameof(CellCoordsText));
                OnPropertyChanged(nameof(ChunkCoordsText));
                OnModelEdited();
            }
        }
    }

    public string PosYText
    {
        get => CurrentPlayer?.MovingObject.Y.ToString("0.###", CultureInfo.InvariantCulture) ?? "0";
        set
        {
            if (CurrentPlayer is { } p && TryParseFloat(value, out float v))
            {
                p.MovingObject.Y = v;
                OnPropertyChanged(nameof(CellCoordsText));
                OnPropertyChanged(nameof(ChunkCoordsText));
                OnModelEdited();
            }
        }
    }

    public string PosZText
    {
        get => CurrentPlayer?.MovingObject.Z.ToString("0.###", CultureInfo.InvariantCulture) ?? "0";
        set { if (CurrentPlayer is { } p && TryParseFloat(value, out float v)) { p.MovingObject.Z = v; OnModelEdited(); } }
    }

    public string CellCoordsText => CurrentPlayer is null
        ? "-"
        : $"{(int)Math.Floor(CurrentPlayer.MovingObject.X / 300.0)}, {(int)Math.Floor(CurrentPlayer.MovingObject.Y / 300.0)}";

    public string ChunkCoordsText => CurrentPlayer is null
        ? "-"
        : $"{(int)Math.Floor(CurrentPlayer.MovingObject.X / 8.0)}, {(int)Math.Floor(CurrentPlayer.MovingObject.Y / 8.0)}";

    public string DirectionText
    {
        get => CurrentPlayer?.MovingObject.Direction.ToString(CultureInfo.InvariantCulture) ?? "0";
        set
        {
            if (CurrentPlayer is { } p && int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int v))
            {
                p.MovingObject.Direction = v;
                OnModelEdited();
            }
        }
    }

    public string VehicleXText => CurrentPlayer?.Vehicle?.X.ToString("F3", CultureInfo.InvariantCulture) ?? "-";
    public string VehicleYText => CurrentPlayer?.Vehicle?.Y.ToString("F3", CultureInfo.InvariantCulture) ?? "-";
    public string VehicleSeatText => CurrentPlayer?.Vehicle?.Seat.ToString(CultureInfo.InvariantCulture) ?? "-";
    public string VehicleEngineText => CurrentPlayer?.Vehicle?.EngineRunning == true ? "true" : "false";

    /* --- Character tab (Nutrition & Knowledge) --- */
    public string WeightText
    {
        get => CurrentPlayer?.Nutrition.Weight.ToString("0.###", CultureInfo.InvariantCulture) ?? "0";
        set { if (CurrentPlayer is { } p && TryParseFloat(value, out float v)) { p.Nutrition.Weight = v; OnModelEdited(); } }
    }

    public string CaloriesText
    {
        get => CurrentPlayer?.Nutrition.Calories.ToString("0.###", CultureInfo.InvariantCulture) ?? "0";
        set { if (CurrentPlayer is { } p && TryParseFloat(value, out float v)) { p.Nutrition.Calories = v; OnModelEdited(); } }
    }

    public string ProteinsText
    {
        get => CurrentPlayer?.Nutrition.Proteins.ToString("0.###", CultureInfo.InvariantCulture) ?? "0";
        set { if (CurrentPlayer is { } p && TryParseFloat(value, out float v)) { p.Nutrition.Proteins = v; OnModelEdited(); } }
    }

    public string LipidsText
    {
        get => CurrentPlayer?.Nutrition.Lipids.ToString("0.###", CultureInfo.InvariantCulture) ?? "0";
        set { if (CurrentPlayer is { } p && TryParseFloat(value, out float v)) { p.Nutrition.Lipids = v; OnModelEdited(); } }
    }

    public string CarbohydratesText
    {
        get => CurrentPlayer?.Nutrition.Carbohydrates.ToString("0.###", CultureInfo.InvariantCulture) ?? "0";
        set { if (CurrentPlayer is { } p && TryParseFloat(value, out float v)) { p.Nutrition.Carbohydrates = v; OnModelEdited(); } }
    }

    public string KnownRecipesCount => CurrentPlayer?.KnownRecipes.Count.ToString(CultureInfo.InvariantCulture) ?? "0";
    public string ReadBooksCount => CurrentPlayer?.ReadBooks.Count.ToString(CultureInfo.InvariantCulture) ?? "0";
    public string ReadLiteratureCount => CurrentPlayer?.ReadLiterature.Count.ToString(CultureInfo.InvariantCulture) ?? "0";
    public string KnownMediaCount => CurrentPlayer?.KnownMediaLines.Count.ToString(CultureInfo.InvariantCulture) ?? "0";
    public string CraftHistoryCount => (CurrentPlayer?.CraftHistory?.Entries.Count ?? 0).ToString(CultureInfo.InvariantCulture);

    /* --- Inventory tab --- */
    public string InventoryHeaderText => CurrentPlayer is null
        ? "Inventory"
        : $"Inventory — {CurrentPlayer.Inventory.CountItems()} item(s)";

    public string InventorySummaryText => CurrentPlayer is null
        ? string.Empty
        : $"Container \"{(string.IsNullOrEmpty(CurrentPlayer.Inventory.Type) ? "none" : CurrentPlayer.Inventory.Type)}\", "
          + $"capacity {CurrentPlayer.Inventory.Capacity}, {CurrentPlayer.Inventory.Groups.Count} run-length group(s). "
          + "Item names are not resolvable from players.db alone: the registry ID to item type mapping lives in WorldDictionary.bin in the same save folder.";

    /* --- Raw BLOB tab --- */
    public string BlobOriginalSizeText { get => _blobOriginalSizeText; private set => SetField(ref _blobOriginalSizeText, value); }
    public string BlobCurrentSizeText { get => _blobCurrentSizeText; private set => SetField(ref _blobCurrentSizeText, value); }
    public string BlobWorldVersionText { get => _blobWorldVersionText; private set => SetField(ref _blobWorldVersionText, value); }
    public string BlobSupportLevelText { get => _blobSupportLevelText; private set => SetField(ref _blobSupportLevelText, value); }
    public string BlobChangedBytesText { get => _blobChangedBytesText; private set => SetField(ref _blobChangedBytesText, value); }
    public string BlobRoundTripText { get => _blobRoundTripText; private set => SetField(ref _blobRoundTripText, value); }
    public string ByteDiffSummary { get => _byteDiffSummary; private set => SetField(ref _byteDiffSummary, value); }
    public bool IsByteDiffIdentical { get => _isByteDiffIdentical; private set => SetField(ref _isByteDiffIdentical, value); }
    public TraceNode? CurrentTrace => _currentTrace;
    public byte[] CurrentRawBytes => _currentRawBytes;
    public IReadOnlySet<int> HighlightOffsets => _highlightOffsets;

    /* --- Actions --- */

    public void OpenFile(string filePath)
    {
        OpenError = null;
        try
        {
            _state.OpenFile(filePath);
            Players.Clear();
            for (int i = 0; i < _state.Sessions.Count; i++)
            {
                Players.Add(new PlayerSidebarItemViewModel(_state.Sessions[i], i));
            }

            IsOpen = true;
            SelectedPlayerItem = Players.FirstOrDefault();
            RefreshDatabaseSummary();
            ShowToast($"Opened {_state.FileName} ({_state.Sessions.Count} player(s)).");
        }
        catch (Exception ex)
        {
            OpenError = ex.Message;
        }
    }

    public void CloseDatabase()
    {
        _state.Close();
        Players.Clear();
        BodyParts.Clear();
        ActiveTimers.Clear();
        Stats.Clear();
        Perks.Clear();
        Traits.Clear();
        InventoryItems.Clear();
        Changes.Clear();
        ByteDiffRuns.Clear();
        _selectedPlayerItem = null;
        IsOpen = false;
        OpenError = null;
        OnPropertyChanged(nameof(SelectedPlayerItem));
        RefreshDatabaseSummary();
    }

    public void ReviveCurrentPlayer()
    {
        if (CurrentSession is null || CurrentPlayer is null || !IsEditable) return;
        OperationResult result = HealthOps.RevivePlayer(CurrentPlayer);
        CurrentSession.IsDead = false;
        ShowToast($"Revived: {result.Changes.Count} field(s) changed, isDead cleared.");
        LoadSelectedPlayer();
    }

    public void RestoreFullHealthCurrentPlayer()
    {
        if (CurrentSession is null || CurrentPlayer is null || !IsEditable) return;
        OperationResult result = HealthOps.RestoreFullHealth(CurrentPlayer);
        ShowToast($"Healed: {result.Changes.Count} field(s) changed.");
        LoadSelectedPlayer();
    }

    public void RemoveTrait(string trait)
    {
        if (CurrentPlayer is null || !IsEditable) return;
        if (CurrentPlayer.Xp.Traits.Traits.Remove(trait))
        {
            Traits.Remove(trait);
            OnPropertyChanged(nameof(HasNoTraits));
            OnModelEdited();
        }
    }

    public void ResetCurrentPlayer()
    {
        if (CurrentSession is null) return;
        _state.ResetPlayer(CurrentSession);
        ShowToast("Player changes reset.");
        LoadSelectedPlayer();
    }

    public void ResetAllPlayers()
    {
        _state.ResetAll();
        ShowToast("All changes reset.");
        LoadSelectedPlayer();
    }

    public void ExportToFile(string outputPath)
    {
        byte[] exported = _state.Export();
        File.WriteAllBytes(outputPath, exported);
        RefreshSidebarAndSummary();
        ShowToast($"Exported {Path.GetFileName(outputPath)} — back up the original before replacing it.");
    }

    public void ShowToast(string message, bool isError = false)
    {
        ToastIsError = isError;
        ToastMessage = message;
    }

    public void ClearToast() => ToastMessage = null;

    private void LoadSelectedPlayer()
    {
        BodyParts.Clear();
        ActiveTimers.Clear();
        Stats.Clear();
        Perks.Clear();
        Traits.Clear();
        InventoryItems.Clear();

        if (CurrentPlayer is { } player && CurrentSession is { } session)
        {
            bool editable = session.IsEditable;

            foreach (BodyPartData part in player.BodyDamage.Parts)
            {
                BodyParts.Add(new BodyPartRowViewModel(part, editable, () =>
                {
                    RefreshActiveTimers();
                    OnPropertyChanged(nameof(OverallHealth));
                    OnPropertyChanged(nameof(OverallHealthText));
                    OnPropertyChanged(nameof(IsHealthLow));
                    OnPropertyChanged(nameof(IsHealthMid));
                    OnPropertyChanged(nameof(HealthNoteText));
                    OnModelEdited();
                }));
            }

            RefreshActiveTimers();

            foreach (CharacterStatDef stat in StatsData.OrderedStats)
            {
                Stats.Add(new StatFieldViewModel(player.Stats, stat, editable, OnModelEdited));
            }

            var xpByPerk = player.Xp.XpMap.ToDictionary(e => e.Perk, StringComparer.Ordinal);
            foreach (PerkLevelEntry perk in player.Xp.PerkLevels.OrderBy(p => p.Perk, StringComparer.Ordinal))
            {
                xpByPerk.TryGetValue(perk.Perk, out PerkXpEntry? xpEntry);
                Perks.Add(new PerkRowViewModel(perk, xpEntry, editable, OnModelEdited));
            }

            foreach (string trait in player.Xp.Traits.Traits)
            {
                Traits.Add(trait);
            }

            var wornByIndex = player.WornItems.ToDictionary(w => (int)w.ItemIndex, w => w.Location);
            List<InventoryItemData> flatItems = player.Inventory.FlattenItems();
            for (int i = 0; i < flatItems.Count; i++)
            {
                InventoryItemData item = flatItems[i];
                ItemHeaderInfo info = ItemContainerData.DecodeItemHeader(item, session.Record.WorldVersion);

                var eqParts = new List<string>(3);
                if (wornByIndex.TryGetValue(i, out string? loc)) eqParts.Add(loc);
                if (player.PrimaryHandIndex == i) eqParts.Add("primary hand");
                if (player.SecondaryHandIndex == i) eqParts.Add("secondary hand");

                InventoryItems.Add(new InventoryItemRowViewModel(
                    Index: i,
                    RegistryId: item.RegistryId,
                    ItemId: item.Id,
                    Bytes: item.DataLength,
                    Condition: info.Condition is null ? "full" : info.Condition.Value.ToString(CultureInfo.InvariantCulture),
                    Uses: info.Ok ? info.CurrentUses.ToString(CultureInfo.InvariantCulture) : "?",
                    CustomName: info.CustomName ?? string.Empty,
                    Equipped: string.Join(", ", eqParts)));
            }
        }

        OnPropertyChanged(string.Empty);
        RefreshChanges();
        RefreshSidebarAndSummary();
        if (SelectedTabIndex == 5)
        {
            RefreshRawBlob();
        }
    }

    private void RefreshActiveTimers()
    {
        ActiveTimers.Clear();
        if (CurrentPlayer is null)
        {
            OnPropertyChanged(nameof(HasActiveTimers));
            return;
        }

        foreach (BodyPartData part in CurrentPlayer.BodyDamage.Parts)
        {
            if (part.FractureTime == 0f && part.BurnTime == 0f && part.BleedingTime == 0f
                && part.DeepWoundTime == 0f && part.AdditionalPain == 0f)
            {
                continue;
            }

            ActiveTimers.Add(new ActiveTimerRowViewModel(
                BodyDamageData.GetPartLabel(part.Type),
                part.FractureTime.ToString("F2", CultureInfo.InvariantCulture),
                part.BurnTime.ToString("F2", CultureInfo.InvariantCulture),
                part.BleedingTime.ToString("F2", CultureInfo.InvariantCulture),
                part.DeepWoundTime.ToString("F2", CultureInfo.InvariantCulture),
                part.AdditionalPain.ToString("F2", CultureInfo.InvariantCulture)));
        }

        OnPropertyChanged(nameof(HasActiveTimers));
    }

    private void OnModelEdited()
    {
        RefreshChanges();
        RefreshSidebarAndSummary();
        OnPropertyChanged(nameof(HeaderIsDead));
        OnPropertyChanged(nameof(OverallHealth));
        OnPropertyChanged(nameof(OverallHealthText));
        OnPropertyChanged(nameof(IsHealthLow));
        OnPropertyChanged(nameof(IsHealthMid));
        OnPropertyChanged(nameof(HealthNoteText));
        if (SelectedTabIndex == 5)
        {
            RefreshRawBlob();
        }
    }

    private void RefreshChanges()
    {
        Changes.Clear();
        if (CurrentSession is not null)
        {
            foreach (FieldChange c in _state.GetChanges(CurrentSession))
            {
                Changes.Add(new ChangeItemViewModel(
                    c.Path,
                    DiffOps.FormatChangeValue(c.Before),
                    DiffOps.FormatChangeValue(c.After)));
            }
        }

        OnPropertyChanged(nameof(HasNoChanges));
        OnPropertyChanged(nameof(CanResetPlayer));
    }

    private void RefreshSidebarAndSummary()
    {
        foreach (PlayerSidebarItemViewModel item in Players)
        {
            item.Refresh(_state.IsModified(item.Session));
        }

        RefreshDatabaseSummary();
    }

    private void RefreshDatabaseSummary()
    {
        OnPropertyChanged(nameof(DbFileName));
        OnPropertyChanged(nameof(DbSizeText));
        OnPropertyChanged(nameof(DbPlayerCountText));
        OnPropertyChanged(nameof(DbModifiedCountText));
        OnPropertyChanged(nameof(DbWorldName));
        OnPropertyChanged(nameof(DbWorldVersion));
        OnPropertyChanged(nameof(ModifiedCount));
        OnPropertyChanged(nameof(ModifiedSummaryText));
    }

    private void RefreshRawBlob()
    {
        ByteDiffRuns.Clear();
        if (CurrentSession is null)
        {
            _currentTrace = null;
            _currentRawBytes = [];
            _highlightOffsets = new HashSet<int>();
            RawBlobUpdated?.Invoke();
            return;
        }

        byte[] current = _state.CurrentBlob(CurrentSession);
        ByteDiffResult diff = DiffOps.DiffBytes(CurrentSession.OriginalBlob, current);

        BlobOriginalSizeText = $"{CurrentSession.OriginalBlob.Length} bytes ({FormatBytes(CurrentSession.OriginalBlob.Length)})";
        BlobCurrentSizeText = $"{current.Length} bytes";
        BlobWorldVersionText = CurrentSession.Record.WorldVersion.ToString(CultureInfo.InvariantCulture);
        BlobSupportLevelText = CurrentSession.VersionSupport.Level.ToString().ToLowerInvariant();
        BlobChangedBytesText = diff.ChangedBytes.ToString(CultureInfo.InvariantCulture);
        BlobRoundTripText = diff.Identical ? "byte identical" : "modified";

        IsByteDiffIdentical = diff.Identical;
        ByteDiffSummary = diff.Identical
            ? "The serialized BLOB is byte-for-byte identical to the original."
            : $"{diff.ChangedBytes} byte(s) changed across {diff.Runs.Count} run(s). Length {diff.BeforeLength} → {diff.AfterLength}."
              + (diff.Truncated ? " (list truncated)" : string.Empty);

        var highlight = new HashSet<int>();
        foreach (ByteRunDiff run in diff.Runs)
        {
            for (int i = run.Offset; i < run.Offset + run.Length; i++)
            {
                highlight.Add(i);
            }

            ByteDiffRuns.Add(new ByteDiffRunViewModel(
                $"0x{run.Offset:x4}  ({run.Length} bytes)",
                $"- {FormatHexRun(run.Before)}",
                $"+ {FormatHexRun(run.After)}"));
        }

        _currentTrace = CurrentSession.Working is not null
            ? PlayerBlobCodec.Trace(CurrentSession.Working, CurrentSession.Record.WorldVersion)
            : null;
        _currentRawBytes = current;
        _highlightOffsets = highlight;
        RawBlobUpdated?.Invoke();
    }

    private static string FormatHexRun(byte[] bytes)
    {
        int take = Math.Min(bytes.Length, 24);
        string hex = string.Join(' ', bytes.Take(take).Select(b => b.ToString("x2")));
        return bytes.Length > 24 ? $"{hex} ... (+{bytes.Length - 24})" : hex;
    }

    private static string FormatBytes(long size)
    {
        if (size < 1024) return $"{size} B";
        if (size < 1024 * 1024) return $"{size / 1024.0:F1} KB";
        return $"{size / (1024.0 * 1024.0):F2} MB";
    }

    private static bool TryParseFloat(string text, out float value) =>
        float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
        || float.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out value);

    private static bool TryParseDouble(string text, out double value) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
        || double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out value);

    public void Dispose() => _state.Dispose();
}
