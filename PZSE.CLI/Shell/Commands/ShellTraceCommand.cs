using System.ComponentModel;
using PZSE.CLI.Formatting;
using PZSE.Core.Save;
using PZSE.Core.Save.Session;
using Spectre.Console.Cli;

namespace PZSE.CLI.Shell.Commands;

public sealed class ShellTraceSettings : CommandSettings
{
    [CommandOption("-d|--depth <DEPTH>")]
    [DefaultValue(2)]
    public int Depth { get; init; } = 2;

    [CommandArgument(0, "[PLAYER]")]
    public string? Player { get; init; }
}

public sealed class ShellTraceCommand(ShellContext ctx) : Command<ShellTraceSettings>
{
    public override int Execute(CommandContext context, ShellTraceSettings settings, CancellationToken cancellationToken)
    {
        PlayerSession session = ctx.ResolvePlayer(settings.Player);
        ShellContext.EnsureParsed(session);
        SpectreRenderer.WriteTraceTree(
            ctx.Console,
            PlayerBlobCodec.Trace(session.Working!, session.Record.WorldVersion),
            settings.Depth);
        return 0;
    }
}
