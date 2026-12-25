using PZSE.Core.Save;
using PZSE.Core.Save.Ops;
using PZSE.Core.Save.Session;
using Spectre.Console;
using Spectre.Console.Cli;

namespace PZSE.CLI.Shell.Commands;

public sealed class ShellVerifyCommand(ShellContext ctx) : Command
{
    public override int Execute(CommandContext context, CancellationToken cancellationToken)
    {
        ctx.EnsureOpen();
        int failures = 0;
        foreach (PlayerSession session in ctx.State.Sessions)
        {
            string label = $"{session.Record.Table.ToSqlName()}#{session.Record.Id} ({session.Record.Name ?? session.Record.Username ?? "unnamed"})";
            if (session.ParseError is not null || session.Working is null || session.Working.TrailingBytes.Length > 0)
            {
                ctx.Console.MarkupLine($"[red][[FAIL]][/] {Markup.Escape(label)}");
                failures++;
                continue;
            }

            byte[] reserialized = PlayerBlobCodec.Serialize(session.Working, session.Record.WorldVersion);
            ByteDiffResult diff = DiffOps.DiffBytes(session.OriginalBlob, reserialized);
            if (!diff.Identical)
            {
                ctx.Console.MarkupLine($"[red][[FAIL]][/] {Markup.Escape(label)}: round-trip mismatch ({diff.ChangedBytes} B)");
                failures++;
                continue;
            }

            ctx.Console.MarkupLine($"[green][[OK]][/]   {Markup.Escape(label)} · v{session.Record.WorldVersion} · {session.OriginalBlob.Length} B");
        }
        return failures == 0 ? 0 : 1;
    }
}
