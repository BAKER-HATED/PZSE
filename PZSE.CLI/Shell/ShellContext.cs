using PZSE.CLI.Commands;
using PZSE.Core.Save;
using PZSE.Core.Save.Session;
using Spectre.Console;

namespace PZSE.CLI.Shell;

public sealed class ShellContext(IAnsiConsole console, TextReader? scriptedInput = null) : IDisposable
{
    public IAnsiConsole Console { get; } = console;
    public EditorState State { get; } = new();
    public TextReader? ScriptedInput { get; } = scriptedInput;
    public bool ShouldExit { get; set; }

    public void EnsureOpen()
    {
        if (State.Database is null)
        {
            throw new InvalidOperationException("No database is open. Use 'open <path-to-players.db>' first.");
        }
    }

    public PlayerSession ResolvePlayer(string? selector)
    {
        EnsureOpen();
        if (!string.IsNullOrWhiteSpace(selector))
        {
            return PlayerSelector.Resolve(State.Sessions, selector);
        }

        return State.Selected ?? throw new InvalidOperationException("No player selected.");
    }

    public static void EnsureParsed(PlayerSession session)
    {
        if (session.Working is null)
        {
            throw new InvalidOperationException($"Player BLOB could not be parsed: {session.ParseError?.Message}");
        }
    }

    public static void EnsureEditable(PlayerSession session)
    {
        if (!session.IsEditable || session.Working is null)
        {
            throw new InvalidOperationException(
                $"Player '{session.Record.Name ?? session.Record.Id.ToString()}' is read-only " +
                $"(version support: {session.VersionSupport.Level}, parse error: {session.ParseError?.Message ?? "none"}).");
        }
    }

    public static string SaveDatabase(EditorState state, string sourcePath, string? outPath, bool inPlace, bool noBackup)
    {
        string targetPath;
        if (!string.IsNullOrEmpty(outPath))
        {
            targetPath = outPath;
        }
        else if (inPlace)
        {
            targetPath = sourcePath;
        }
        else
        {
            string dir = Path.GetDirectoryName(sourcePath) ?? Directory.GetCurrentDirectory();
            string name = Path.GetFileNameWithoutExtension(sourcePath);
            string ext = Path.GetExtension(sourcePath);
            targetPath = Path.Combine(dir, $"{name}.edited{ext}");
        }

        if (!noBackup
            && File.Exists(targetPath)
            && string.Equals(Path.GetFullPath(targetPath), Path.GetFullPath(sourcePath), StringComparison.OrdinalIgnoreCase))
        {
            File.Copy(targetPath, $"{targetPath}.bak", overwrite: true);
        }

        byte[] bytes = state.Export();
        File.WriteAllBytes(targetPath, bytes);
        long? savedSize = state.FilePath is not null
            && string.Equals(Path.GetFullPath(targetPath), Path.GetFullPath(state.FilePath), StringComparison.OrdinalIgnoreCase)
            ? bytes.Length
            : null;
        state.MarkSaved(savedSize);
        return targetPath;
    }

    public bool ConfirmDiscard(string prompt)
    {
        if (ScriptedInput is not null)
        {
            Console.MarkupLine($"[yellow]{Markup.Escape(prompt)}[/]");
            string? answer = ScriptedInput.ReadLine();
            return answer is not null && answer.Trim().Equals("y", StringComparison.OrdinalIgnoreCase);
        }

        return Console.Confirm(prompt, defaultValue: false);
    }

    public void Dispose() => State.Dispose();
}
