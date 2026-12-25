using PZSE.CLI.Commands;
using Spectre.Console.Cli;

namespace PZSE.CLI.Shell.Commands;

public sealed class ShellSavesCommand(ShellContext ctx) : Command
{
    public override int Execute(CommandContext context, CancellationToken cancellationToken)
    {
        CliApplication.WriteSavedDatabases(ctx.Console);
        return 0;
    }
}