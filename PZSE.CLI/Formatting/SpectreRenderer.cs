using System.Globalization;
using PZSE.CLI.Commands;
using PZSE.Core.Save;
using PZSE.Core.Save.Blocks;
using PZSE.Core.Save.Ops;
using PZSE.Core.Save.Session;
using PZSE.Core.Trace;
using Spectre.Console;

namespace PZSE.CLI.Formatting;

public static class SpectreRenderer
{
    public static void WritePlayersTable(IAnsiConsole console, EditorState state)
    {
        if (state.Sessions.Count == 0)
        {
            console.MarkupLine("[grey]No players found.[/]");
            return;
        }

        var table = new Table()
            .Border(TableBorder.Simple)
            .BorderColor(Color.Grey35)
            .AddColumn("#")
            .AddColumn("Row")
            .AddColumn("Name")
            .AddColumn("User")
            .AddColumn("State")
            .AddColumn(new TableColumn("HP").RightAligned())
            .AddColumn("Pos")
            .AddColumn(new TableColumn("Ver").RightAligned())
            .AddColumn(new TableColumn("Size").RightAligned());

        for (int i = 0; i < state.Sessions.Count; i++)
        {
            PlayerSession s = state.Sessions[i];
            PlayerRecord r = s.Record;
            string idx = i == state.SelectedIndex ? $"[orange1]>{i + 1}[/]" : $" {i + 1}";
            string tableId = $"{(r.Table == PlayerTable.NetworkPlayers ? "net" : "loc")}:{r.Id}";
            string name = Markup.Escape(r.Name ?? "(unnamed)");
            string user = Markup.Escape(r.Username ?? "-");

            string stateMarkup;
            if (s.ParseError is not null)
            {
                stateMarkup = "[red]UNREADABLE[/]";
            }
            else if (s.IsDeadEffective)
            {
                stateMarkup = "[red]DEAD[/]";
            }
            else
            {
                stateMarkup = "[green]ALIVE[/]";
            }

            if (state.IsModified(s))
            {
                stateMarkup += " [yellow]*[/]";
            }

            string hp = s.Working is not null
                ? BodyDamageData.CalculateOverallHealth(s.Working.BodyDamage.Parts).ToString("0.0", CultureInfo.InvariantCulture)
                : "?";
            string pos = $"{Math.Round(r.X)}, {Math.Round(r.Y)}, {Math.Round(r.Z)}";

            table.AddRow(
                idx,
                Markup.Escape(tableId),
                name,
                user,
                stateMarkup,
                hp,
                pos,
                r.WorldVersion.ToString(CultureInfo.InvariantCulture),
                $"{s.OriginalBlob.Length} B");
        }

        console.Write(table);
    }

    public static void WriteDatabaseInfo(IAnsiConsole console, EditorState state)
    {
        var grid = new Grid().AddColumn().AddColumn();
        grid.AddRow("[grey]File[/]", Markup.Escape(state.FilePath ?? state.FileName));
        grid.AddRow("[grey]Size[/]", $"{state.FileSize} bytes");
        grid.AddRow("[grey]Players[/]", $"{state.Sessions.Count} (modified: {state.ModifiedCount})");

        if (state.Info is not null)
        {
            string tables = string.Join(", ", state.Info.Tables.Select(t => $"{t.Name} ({t.RowCount})"));
            grid.AddRow("[grey]Tables[/]", Markup.Escape(tables));
        }

        console.Write(new Panel(grid)
            .Header("[orange1]Database[/]")
            .BorderColor(Color.Grey35));
    }

    public static void WritePlayerSummary(IAnsiConsole console, EditorState state, PlayerSession session)
    {
        PlayerRecord r = session.Record;
        var grid = new Grid().AddColumn().AddColumn();
        grid.AddRow("[grey]Player[/]", $"[bold]{Markup.Escape(r.Name ?? "(unnamed)")}[/] [[{Markup.Escape(r.Table.ToSqlName())} #{r.Id}]]");
        if (!string.IsNullOrEmpty(r.Username)) grid.AddRow("[grey]Username[/]", Markup.Escape(r.Username));
        if (!string.IsNullOrEmpty(r.SteamId)) grid.AddRow("[grey]Steam ID[/]", Markup.Escape(r.SteamId));
        if (!string.IsNullOrEmpty(r.World)) grid.AddRow("[grey]World[/]", Markup.Escape(r.World));
        grid.AddRow("[grey]WorldVersion[/]", $"{r.WorldVersion} ({session.VersionSupport.Level})");
        grid.AddRow("[grey]SQL isDead[/]", session.IsDead ? "[red]true[/]" : "[green]false[/]");
        grid.AddRow("[grey]BLOB size[/]", $"{session.OriginalBlob.Length} bytes");

        if (session.ParseError is not null)
        {
            grid.AddRow("[red]Parse error[/]", Markup.Escape(session.ParseError.Message));
        }
        else if (session.Working is not null)
        {
            PlayerBlob p = session.Working;
            double hp = BodyDamageData.CalculateOverallHealth(p.BodyDamage.Parts);
            int injuries = HealthOps.CountInjuries(p);
            string hpStatus = session.IsDeadEffective ? "[red]DEAD[/]" : "[green]ALIVE[/]";
            grid.AddRow("[grey]Overall HP[/]", $"{hp:0.0} / 100 ({hpStatus}, injured parts: {injuries})");

            if (p.Descriptor is { } d)
            {
                grid.AddRow("[grey]Identity[/]", $"{Markup.Escape(d.Forename)} {Markup.Escape(d.Surname)} ({(d.Female ? "Female" : "Male")}), {Markup.Escape(d.Profession)}");
            }
            grid.AddRow("[grey]Display name[/]", Markup.Escape(p.DisplayName));
            grid.AddRow("[grey]Position[/]", $"X={p.MovingObject.X:0.###}, Y={p.MovingObject.Y:0.###}, Z={p.MovingObject.Z:0.###}, dir={p.MovingObject.Direction}");
            grid.AddRow("[grey]Survival[/]", $"{p.HoursSurvived:0.#}h, {p.ZombieKills} zombie kills, {p.SurvivorKills} survivor kills");
            grid.AddRow("[grey]Nutrition[/]", $"weight={p.Nutrition.Weight:0.#} kg, calories={p.Nutrition.Calories:0.#}");
            grid.AddRow("[grey]Flags[/]", $"onFire={p.OnFire}, asleep={p.Asleep}, unlimitedCarry={p.Flags.UnlimitedCarry}, unlimitedEndurance={p.Flags.UnlimitedEndurance}");
            grid.AddRow("[grey]Progression[/]", $"level={p.Xp.Level}, traits={p.Xp.Traits.Traits.Count}, perks={p.Xp.PerkLevels.Count}, items={p.Inventory.CountItems()}");
            grid.AddRow("[grey]Modified[/]", state.IsModified(session) ? "[yellow]yes[/]" : "no");
        }

        console.Write(new Panel(grid)
            .Header($"[orange1]{Markup.Escape(r.Name ?? r.Username ?? "Player")}[/]")
            .BorderColor(Color.Grey35));
    }

    public static void WriteBodyParts(IAnsiConsole console, PlayerBlob player)
    {
        double hp = BodyDamageData.CalculateOverallHealth(player.BodyDamage.Parts);
        string hpColor = hp <= 0 ? "red" : hp < 50 ? "yellow" : "green";
        console.MarkupLine($"Overall health: [{hpColor}]{hp:0.0} / 100[/]  (injured parts: {HealthOps.CountInjuries(player)})");

        var table = new Table()
            .Border(TableBorder.Rounded)
            .BorderColor(Color.Grey35)
            .AddColumn("Part")
            .AddColumn("Type")
            .AddColumn(new TableColumn("HP").RightAligned())
            .AddColumn("Flags");

        foreach (BodyPartData part in player.BodyDamage.Parts)
        {
            var flags = new List<string>();
            if (part.Bleeding) flags.Add("[red]Bleed[/]");
            if (part.Bitten) flags.Add("[red]Bite[/]");
            if (part.Scratched) flags.Add("[yellow]Scratch[/]");
            if (part.Cut) flags.Add("[yellow]Cut[/]");
            if (part.DeepWounded) flags.Add("[red]DeepWound[/]");
            if (part.Infected) flags.Add("[red]ZInf[/]");
            if (part.FakeInfected) flags.Add("[yellow]FakeInf[/]");
            if (part.InfectedWound) flags.Add("[yellow]WoundInf[/]");
            if (part.HaveGlass) flags.Add("[yellow]Glass[/]");
            if (part.HaveBullet) flags.Add("[red]Bullet[/]");
            if (part.Bandaged) flags.Add("[cyan]Bandaged[/]");
            if (part.Stitched) flags.Add("[cyan]Stitched[/]");
            if (part.Splint) flags.Add("[cyan]Splint[/]");
            if (part.FractureTime > 0) flags.Add($"[red]Fracture({part.FractureTime:0.#})[/]");
            if (part.BurnTime > 0) flags.Add($"[red]Burn({part.BurnTime:0.#})[/]");

            string label = Markup.Escape(BodyDamageData.GetPartLabel(part.Type));
            bool hurt = part.Health < 100f || flags.Count > 0;
            string hpText = part.Health.ToString("0.0", CultureInfo.InvariantCulture);

            table.AddRow(
                hurt ? $"[yellow]{label}[/]" : label,
                $"[grey]{part.Type}[/]",
                hurt ? $"[yellow]{hpText}[/]" : $"[green]{hpText}[/]",
                flags.Count == 0 ? "[grey]-[/]" : string.Join(", ", flags));
        }

        console.Write(table);
        BodyDamageMainFields m = player.BodyDamage.Main;
        console.MarkupLine($"[grey]Main:[/] infectionTime={m.InfectionTime:0.##}, mortalityDuration={m.InfectionMortalityDuration:0.##}, coldDamageStage={m.ColdDamageStage:0.##}, hasACold={m.HasACold}");
    }

    public static void WriteStats(IAnsiConsole console, PlayerBlob player)
    {
        var table = new Table()
            .Border(TableBorder.Rounded)
            .BorderColor(Color.Grey35)
            .AddColumn("Stat")
            .AddColumn(new TableColumn("Value").RightAligned())
            .AddColumn("Range")
            .AddColumn("Label");

        foreach (CharacterStatDef def in StatsData.OrderedStats)
        {
            string val = player.Stats[def.Id].ToString("0.###", CultureInfo.InvariantCulture);
            string range = $"{def.Min.ToString(CultureInfo.InvariantCulture)} .. {def.Max.ToString(CultureInfo.InvariantCulture)}";
            table.AddRow(def.Id, val, $"[grey]{range}[/]", Markup.Escape(def.Label));
        }

        console.Write(table);
    }

    public static void WritePerksAndTraits(IAnsiConsole console, PlayerBlob player)
    {
        if (player.Xp.Traits.Traits.Count == 0)
        {
            console.MarkupLine("[grey]Traits: (none)[/]");
        }
        else
        {
            console.MarkupLine("[bold]Traits:[/] " + string.Join(", ", player.Xp.Traits.Traits.Select(t => $"[cyan]{Markup.Escape(t)}[/]")));
        }

        var table = new Table()
            .Border(TableBorder.Rounded)
            .BorderColor(Color.Grey35)
            .AddColumn("Perk")
            .AddColumn(new TableColumn("Level").RightAligned())
            .AddColumn(new TableColumn("XP").RightAligned());

        var xpByPerk = player.Xp.XpMap.ToDictionary(x => x.Perk, StringComparer.Ordinal);
        foreach (PerkLevelEntry perk in player.Xp.PerkLevels.OrderBy(p => p.Perk, StringComparer.Ordinal))
        {
            string xp = xpByPerk.TryGetValue(perk.Perk, out PerkXpEntry? x)
                ? x.Xp.ToString("0.###", CultureInfo.InvariantCulture)
                : "-";
            table.AddRow(Markup.Escape(perk.Perk), perk.Level.ToString(CultureInfo.InvariantCulture), xp);
        }

        console.Write(table);
    }

    public static void WriteInventory(IAnsiConsole console, PlayerBlob player, int worldVersion)
    {
        console.MarkupLine($"Container [bold]\"{Markup.Escape(player.Inventory.Type)}\"[/], capacity={player.Inventory.Capacity}, items={player.Inventory.CountItems()}");
        List<InventoryItemData> flat = player.Inventory.FlattenItems();
        if (flat.Count == 0)
        {
            console.MarkupLine("[grey](empty)[/]");
            return;
        }

        var wornByIndex = player.WornItems.ToDictionary(w => (int)w.ItemIndex, w => w.Location);
        var table = new Table()
            .Border(TableBorder.Rounded)
            .BorderColor(Color.Grey35)
            .AddColumn("#")
            .AddColumn(new TableColumn("RegID").RightAligned())
            .AddColumn(new TableColumn("ItemID").RightAligned())
            .AddColumn(new TableColumn("Bytes").RightAligned())
            .AddColumn("Condition")
            .AddColumn(new TableColumn("Uses").RightAligned())
            .AddColumn("CustomName")
            .AddColumn("Equipped");

        for (int i = 0; i < flat.Count; i++)
        {
            InventoryItemData item = flat[i];
            ItemHeaderInfo info = ItemContainerData.DecodeItemHeader(item, worldVersion);
            var eq = new List<string>();
            if (wornByIndex.TryGetValue(i, out string? loc)) eq.Add(loc);
            if (player.PrimaryHandIndex == i) eq.Add("primary");
            if (player.SecondaryHandIndex == i) eq.Add("secondary");

            table.AddRow(
                i.ToString(CultureInfo.InvariantCulture),
                item.RegistryId.ToString(CultureInfo.InvariantCulture),
                item.Id.ToString(CultureInfo.InvariantCulture),
                item.DataLength.ToString(CultureInfo.InvariantCulture),
                info.Condition is null ? "[green]full[/]" : info.Condition.Value.ToString(CultureInfo.InvariantCulture),
                info.Ok ? info.CurrentUses.ToString(CultureInfo.InvariantCulture) : "?",
                Markup.Escape(info.CustomName ?? string.Empty),
                Markup.Escape(string.Join(", ", eq)));
        }

        console.Write(table);
    }

    public static void WriteFieldChanges(IAnsiConsole console, IReadOnlyList<FieldChange> changes)
    {
        foreach (FieldChange c in changes)
        {
            string before = Markup.Escape(DiffOps.FormatChangeValue(c.Before));
            string after = Markup.Escape(DiffOps.FormatChangeValue(c.After));
            console.MarkupLine($"  [cyan]{Markup.Escape(c.Path)}[/]: [red]{before}[/] [grey]->[/] [green]{after}[/]");
        }
    }

    public static void WriteChanges(IAnsiConsole console, EditorState state, PlayerSession session)
    {
        IReadOnlyList<FieldChange> changes = state.GetChanges(session);
        if (changes.Count == 0)
        {
            console.MarkupLine("[grey]No semantic changes.[/]");
        }
        else
        {
            var table = new Table()
                .Border(TableBorder.Rounded)
                .BorderColor(Color.Grey35)
                .AddColumn("Field")
                .AddColumn("Before")
                .AddColumn("After");

            foreach (FieldChange c in changes)
            {
                table.AddRow(
                    Markup.Escape(c.Path),
                    $"[red]{Markup.Escape(DiffOps.FormatChangeValue(c.Before))}[/]",
                    $"[green]{Markup.Escape(DiffOps.FormatChangeValue(c.After))}[/]");
            }

            console.Write(table);
        }

        byte[] current = state.CurrentBlob(session);
        ByteDiffResult diff = DiffOps.DiffBytes(session.OriginalBlob, current);
        console.MarkupLine(diff.Identical
            ? "[green]BLOB is byte-for-byte identical to the original.[/]"
            : $"[yellow]BLOB byte diff:[/] {diff.ChangedBytes} byte(s) changed across {diff.Runs.Count} run(s) (length {diff.BeforeLength} -> {diff.AfterLength}).");
    }

    public static void WriteTraceTree(IAnsiConsole console, TraceNode root, int maxDepth = 3)
    {
        var tree = new Tree($"[orange1]{Markup.Escape(root.Name)}[/] [grey]({root.Size} B)[/]");

        void Populate(IHasTreeNodes parent, TraceNode node, int depth)
        {
            string val = node.IsScope || node.Value is null
                ? string.Empty
                : $" [green]= {Markup.Escape(node.Value.ToString() ?? "")}[/]";
            string cond = string.IsNullOrEmpty(node.Condition) ? string.Empty : $" [yellow][[{Markup.Escape(node.Condition)}]][/]";
            string src = string.IsNullOrEmpty(node.Source) ? string.Empty : $" [grey]({Markup.Escape(node.Source)})[/]";

            string label = $"[grey]0x{node.Offset:x4} {node.Size,6} B[/] [deepskyblue1]{Markup.Escape(node.Type)}[/] [bold]{Markup.Escape(node.Name)}[/]{val}{cond}{src}";
            TreeNode childNode = parent.AddNode(label);

            if (depth >= maxDepth) return;
            foreach (TraceNode child in node.Children)
            {
                Populate(childNode, child, depth + 1);
            }
        }

        foreach (TraceNode child in root.Children)
        {
            Populate(tree, child, 1);
        }

        console.Write(tree);
    }

    public static void WriteSupportedFields(IAnsiConsole console)
    {
        var table = new Table()
            .Border(TableBorder.Rounded)
            .BorderColor(Color.Grey35)
            .AddColumn("Field")
            .AddColumn("Description");

        foreach ((string name, string desc) in FieldEditor.SupportedFields)
        {
            table.AddRow($"[cyan]{Markup.Escape(name)}[/]", Markup.Escape(desc));
        }

        console.Write(table);
    }
}
