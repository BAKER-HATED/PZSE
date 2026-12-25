using PZSE.CLI.Commands;
using PZSE.CLI.Formatting;
using PZSE.Core.Save.Ops;
using PZSE.Core.Save.Session;
using Spectre.Console;
using Spectre.Console.Cli;

namespace PZSE.CLI.Shell.Commands;

public sealed class ShellSetSettings : CommandSettings
{
    [CommandArgument(0, "<FIELD>")]
    public string Field { get; init; } = string.Empty;

    [CommandArgument(1, "<VALUE>")]
    public string Value { get; init; } = string.Empty;
}

public sealed class ShellSetCommand(ShellContext ctx) : Command<ShellSetSettings>
{
    public override int Execute(CommandContext context, ShellSetSettings settings, CancellationToken cancellationToken)
    {
        PlayerSession session = ctx.ResolvePlayer(null);
        FieldChange change = FieldEditor.SetField(session, settings.Field, settings.Value);
        ctx.Console.MarkupLine($"[green]Updated[/] '{Markup.Escape(session.Record.Name ?? "player")}':");
        SpectreRenderer.WriteFieldChanges(ctx.Console, [change]);
        return 0;
    }
}
