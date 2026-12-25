using Spectre.Console;
using Spectre.Console.Cli;

namespace PZSE.CLI.Shell.Commands;

public sealed class ShellCloseCommand(ShellContext ctx) : Command
{
    public override int Execute(CommandContext context, CancellationToken cancellationToken)
    {
        ctx.EnsureOpen();
        if (ctx.State.ModifiedCount > 0 && !ctx.ConfirmDiscard("Discard unsaved changes and close database?"))
        {
            return 0;
        }

        ctx.State.Close();
        ctx.Console.MarkupLine("[grey]Database closed.[/]");
        return 0;
    }
}