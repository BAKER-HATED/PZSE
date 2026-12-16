using PZSE.CLI.Commands;
using PZSE.Core.Save.Blocks;
using PZSE.Core.Save.Session;
using RadLine;

namespace PZSE.CLI.Shell;

public sealed class ShellCompletion(ShellContext context) : ITextCompletion
{
    public static readonly string[] CommandNames =
    [
        "open", "close", "saves", "list", "ls", "db", "select", "use",
        "info", "status", "health", "parts", "stats", "perks", "traits",
        "inventory", "inv", "revive", "heal", "tp", "set", "fields",
        "rm-trait", "diff", "changes", "trace", "verify", "reset",
        "save", "export", "clear", "help", "exit", "quit"
    ];

    public IEnumerable<string> GetCompletions(string prefix, string word, string suffix)
    {
        string trimmedPrefix = prefix.TrimStart();
        if (string.IsNullOrEmpty(trimmedPrefix))
        {
            return Filter(CommandNames, word);
        }

        List<string> tokens = InteractiveShell.SplitCommandLine(trimmedPrefix);
        if (tokens.Count == 0)
        {
            return Filter(CommandNames, word);
        }

        string cmd = tokens[0].ToLowerInvariant();
        if (tokens.Count == 1)
        {
            return cmd switch
            {
                "select" or "use" or "info" or "status" or "health" or "parts" or "stats"
                    or "perks" or "traits" or "inventory" or "inv" or "revive" or "heal"
                    or "diff" or "changes" => CompletePlayers(word),
                "set" => CompleteFields(word),
                "rm-trait" => CompleteTraits(word),
                "open" or "save" or "export" => CompletePaths(word),
                "reset" => Filter(["all"], word),
                _ => []
            };
        }

        return [];
    }

    private IEnumerable<string> CompletePlayers(string word)
    {
        if (context.State.Sessions.Count == 0) return [];
        var candidates = new List<string>();
        for (int i = 0; i < context.State.Sessions.Count; i++)
        {
            PlayerSession s = context.State.Sessions[i];
            if (!string.IsNullOrEmpty(s.Record.Username)) candidates.Add(s.Record.Username);
            if (!string.IsNullOrEmpty(s.Record.Name))
            {
                candidates.Add(s.Record.Name.Contains(' ') ? $"\"{s.Record.Name}\"" : s.Record.Name);
            }
            candidates.Add($"#{i + 1}");
        }
        return Filter(candidates.Distinct(StringComparer.OrdinalIgnoreCase), word);
    }

    private IEnumerable<string> CompleteFields(string word)
    {
        var fields = new List<string>();
        foreach ((string name, _) in FieldEditor.SupportedFields)
        {
            if (!name.Contains('<')) fields.Add(name);
        }
        foreach (CharacterStatDef stat in StatsData.OrderedStats)
        {
            fields.Add($"stat:{stat.Id}");
        }
        foreach (BodyPartType part in BodyDamageData.OrderedPartTypes)
        {
            fields.Add($"part:{part}.health");
        }
        if (context.State.Selected?.Working is { } p)
        {
            foreach (PerkLevelEntry perk in p.Xp.PerkLevels)
            {
                fields.Add($"perk:{perk.Perk}");
            }
            foreach (PerkXpEntry xp in p.Xp.XpMap)
            {
                fields.Add($"xp:{xp.Perk}");
            }
        }
        return Filter(fields, word);
    }

    private IEnumerable<string> CompleteTraits(string word)
    {
        if (context.State.Selected?.Working is not { } p) return [];
        return Filter(p.Xp.Traits.Traits, word);
    }

    private static IEnumerable<string> CompletePaths(string word)
    {
        try
        {
            string clean = word.Trim('"');
            string? dir = Path.GetDirectoryName(clean);
            string searchDir = string.IsNullOrEmpty(dir) ? Directory.GetCurrentDirectory() : dir;
            string prefix = Path.GetFileName(clean);
            if (!Directory.Exists(searchDir)) return [];

            return Directory.EnumerateFileSystemEntries(searchDir)
                .Select(e => string.IsNullOrEmpty(dir) ? Path.GetFileName(e) : Path.Combine(dir, Path.GetFileName(e)))
                .Where(e => string.IsNullOrEmpty(prefix) || Path.GetFileName(e).StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                .Select(e => e.Contains(' ') ? $"\"{e}\"" : e)
                .Take(20);
        }
        catch
        {
            return [];
        }
    }

    private static IEnumerable<string> Filter(IEnumerable<string> items, string word) =>
        items.Where(x => x.StartsWith(word, StringComparison.OrdinalIgnoreCase));
}
