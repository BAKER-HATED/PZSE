using System.ComponentModel;
using PZSE.Core.Save;
using PZSE.Core.Save.Session;
using Spectre.Console;
using Spectre.Console.Cli;

namespace PZSE.CLI.Shell.Commands;

public sealed class ShellSelectSettings : CommandSettings
{
    [CommandArgument(0, "<PLAYER>")]
    [Description("Player selector (#index, id, network:1, username, or name)")]
    public string Player { get; init; } = string.Empty;
}

public sealed class ShellSelectCommand(ShellContext ctx) : Command<ShellSelectSettings>
{
    public override int Execute(CommandContext context, ShellSelectSettings settings, CancellationToken cancellationToken)
    {
        PlayerSession chosen = ctx.ResolvePlayer(settings.Player);
        ctx.State.SelectedIndex = ctx.State.Sessions.IndexOf(chosen);
        ctx.Console.MarkupLine($"[green]Selected #{ctx.State.SelectedIndex + 1}:[/] {Markup.Escape(chosen.Record.Name ?? "(unnamed)")} ({Markup.Escape(chosen.Record.Username ?? chosen.Record.Table.ToSqlName())})");
        return 0;
    }
}