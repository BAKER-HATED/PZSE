using PZSE.CLI.Formatting;
using Spectre.Console.Cli;

namespace PZSE.CLI.Shell.Commands;

public sealed class ShellDbCommand(ShellContext ctx) : Command
{
    public override int Execute(CommandContext context, CancellationToken cancellationToken)
    {
        ctx.EnsureOpen();
        SpectreRenderer.WriteDatabaseInfo(ctx.Console, ctx.State);
        return 0;
    }
}