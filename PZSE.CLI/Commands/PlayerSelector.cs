using PZSE.Core.Save;
using PZSE.Core.Save.Session;

namespace PZSE.CLI.Commands;

public static class PlayerSelector
{
    public static PlayerSession Resolve(IReadOnlyList<PlayerSession> sessions, string selector)
    {
        if (sessions.Count == 0)
        {
            throw new InvalidOperationException("No players are loaded in the database.");
        }

        string query = selector.Trim();
        if (string.IsNullOrEmpty(query))
        {
            throw new ArgumentException("Player selector cannot be empty.", nameof(selector));
        }

        // Explicit table:id syntax, e.g. network:1 or local:2
        int colon = query.IndexOf(':');
        if (colon > 0 && int.TryParse(query[(colon + 1)..], out int tableRowId))
        {
            string tablePrefix = query[..colon].ToLowerInvariant();
            PlayerTable? table = tablePrefix switch
            {
                "local" or "localplayers" => PlayerTable.LocalPlayers,
                "network" or "networkplayers" => PlayerTable.NetworkPlayers,
                _ => null
            };
            if (table is not null)
            {
                PlayerSession? match = sessions.FirstOrDefault(s => s.Record.Table == table && s.Record.Id == tableRowId);
                if (match is not null) return match;
            }
        }

        // 1-based list index with # prefix, e.g. #1
        if (query.StartsWith('#') && int.TryParse(query[1..], out int listIndex))
        {
            if (listIndex >= 1 && listIndex <= sessions.Count)
            {
                return sessions[listIndex - 1];
            }
            throw new InvalidOperationException($"Player index #{listIndex} is out of range (1..{sessions.Count}).");
        }

        // Exact SQL row ID when numeric
        if (int.TryParse(query, out int rowId))
        {
            List<PlayerSession> byId = sessions.Where(s => s.Record.Id == rowId).ToList();
            if (byId.Count == 1) return byId[0];
            if (byId.Count > 1)
            {
                throw new InvalidOperationException(
                    $"Multiple players have id {rowId} across tables. Use local:{rowId} or network:{rowId}.");
            }
        }

        // Exact username match (case-insensitive)
        List<PlayerSession> byUsername = sessions
            .Where(s => string.Equals(s.Record.Username, query, StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (byUsername.Count == 1) return byUsername[0];
        if (byUsername.Count > 1)
        {
            throw new InvalidOperationException(
                $"Multiple characters match username '{query}'. Use row id (#1, network:1, ...).");
        }

        // Exact full name match (case-insensitive)
        List<PlayerSession> byName = sessions
            .Where(s => string.Equals(s.Record.Name, query, StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (byName.Count == 1) return byName[0];

        // Partial match on username or name
        List<PlayerSession> partial = sessions
            .Where(s =>
                (!string.IsNullOrEmpty(s.Record.Username) && s.Record.Username.Contains(query, StringComparison.OrdinalIgnoreCase))
                || (!string.IsNullOrEmpty(s.Record.Name) && s.Record.Name.Contains(query, StringComparison.OrdinalIgnoreCase)))
            .ToList();
        if (partial.Count == 1) return partial[0];
        if (partial.Count > 1)
        {
            string candidates = string.Join(", ", partial.Select(p => $"#{sessions.ToList().IndexOf(p) + 1} {p.Record.Name ?? "(unnamed)"} ({p.Record.Username ?? p.Record.Table.ToSqlName()})"));
            throw new InvalidOperationException($"Ambiguous player '{query}'. Matches: {candidates}");
        }

        throw new InvalidOperationException($"Player '{query}' not found.");
    }
}
