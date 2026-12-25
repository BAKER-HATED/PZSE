using System.ComponentModel;
using PZSE.CLI.Formatting;
using Spectre.Console;
using Spectre.Console.Cli;

namespace PZSE.CLI.Shell.Commands;

public sealed class ShellOpenSettings : CommandSettings
{
    [CommandArgument(0, "<PATH>")]
    [Description("Path to players.db")]
    public string Path { get; init; } = string.Empty;
}

public sealed class ShellOpenCommand(ShellContext ctx) : Command<ShellOpenSettings>
{
    public override int Execute(CommandContext context, ShellOpenSettings settings, CancellationToken cancellationToken)
    {
        if (ctx.State.ModifiedCount > 0 && !ctx.ConfirmDiscard("Discard unsaved changes and open another file?"))
        {
            return 0;
        }

        ctx.State.OpenFile(settings.Path);
        ctx.Console.MarkupLine($"[green]Opened[/] {Markup.Escape(ctx.State.FileName)} ({ctx.State.Sessions.Count} player(s)).");
        SpectreRenderer.WritePlayersTable(ctx.Console, ctx.State);
        return 0;
    }
}