using PZSE.Core.Save.Ops;

namespace PZSE.Core.Save.Session;

public sealed class PlayerSession
{
    public PlayerRecord Record { get; set; }
    public byte[] OriginalBlob { get; private set; }
    public bool OriginalIsDead { get; private set; }
    public PlayerBlob? Original { get; private set; }
    public PlayerBlob? Working { get; set; }
    public bool IsDead { get; set; }
    public Exception? ParseError { get; }
    public int? ParseErrorOffset { get; }
    public VersionSupport VersionSupport { get; }

    public PlayerSession(PlayerRecord record)
    {
        Record = record;
        OriginalBlob = record.Data.ToArray();
        OriginalIsDead = record.IsDead;

        ParseResult result = PlayerBlobCodec.TryParse(record.Data, record.WorldVersion);
        Original = result.Player;
        Working = result.Player is not null ? PlayerBlobCodec.Parse(record.Data, record.WorldVersion) : null;
        IsDead = record.IsDead;
        ParseError = result.Error;
        ParseErrorOffset = result.ErrorOffset;
        VersionSupport = SaveVersion.GetVersionSupport(record.WorldVersion);
    }

    public bool IsDeadEffective =>
        IsDead || (Working is not null && HealthOps.IsDeadFromBlob(Working));

    public bool IsEditable =>
        Working is not null && VersionSupport.Level != SupportLevel.Unsupported;

    internal void CommitSaved(byte[] savedBlob)
    {
        OriginalBlob = savedBlob;
        OriginalIsDead = IsDead;
        Original = Working is not null
            ? PlayerBlobCodec.Parse(savedBlob, Record.WorldVersion)
            : null;
    }
}

public sealed class EditorState : IDisposable
{
    public PlayersDatabase? Database { get; private set; }
    public DatabaseInfo? Info { get; private set; }
    public string FileName { get; private set; } = string.Empty;
    public string? FilePath { get; private set; }
    public long FileSize { get; private set; }
    public List<PlayerSession> Sessions { get; } = [];
    public int SelectedIndex { get; set; }

    public PlayerSession? Selected =>
        SelectedIndex >= 0 && SelectedIndex < Sessions.Count ? Sessions[SelectedIndex] : null;

    public void OpenFile(string filePath)
    {
        byte[] bytes = File.ReadAllBytes(filePath);
        Open(bytes, Path.GetFileName(filePath), filePath);
    }

    public void Open(byte[] bytes, string fileName, string? filePath = null)
    {
        PlayersDatabase db = PlayersDatabase.Open(bytes);
        List<PlayerRecord> players = db.ListPlayers();
        
        if (players.Count == 0)
        {
            db.Dispose();
            throw new PlayersDatabaseException(
                "This database has no player rows in localPlayers or networkPlayers. " +
                "Make sure you picked players.db and not another save file.");
        }

        Close();
        Database = db;
        Info = db.Describe();
        FileName = fileName;
        FilePath = filePath;
        FileSize = bytes.Length;
        SelectedIndex = 0;
        Sessions.AddRange(players.Select(player => new PlayerSession(player)));
    }

    public void Close()
    {
        Database?.Dispose();
        Database = null;
        Info = null;
        Sessions.Clear();
        FileName = string.Empty;
        FilePath = null;
        FileSize = 0;
        SelectedIndex = 0;
    }

    public byte[] CurrentBlob(PlayerSession session) =>
        session.Working is null
            ? session.OriginalBlob
            : PlayerBlobCodec.Serialize(session.Working, session.Record.WorldVersion);

    public bool IsModified(PlayerSession session)
    {
        if (session.IsDead != session.OriginalIsDead) return true;
        if (session.Working is null) return false;
        byte[] current = CurrentBlob(session);
        return !current.AsSpan().SequenceEqual(session.OriginalBlob);
    }

    public int ModifiedCount => Sessions.Count(IsModified);

    public IReadOnlyList<FieldChange> GetChanges(PlayerSession session)
    {
        var changes = new List<FieldChange>();
        if (session.IsDead != session.OriginalIsDead)
        {
            changes.Add(new FieldChange(
                "database.isDead",
                "Marked dead (SQL column)",
                session.OriginalIsDead,
                session.IsDead));
        }

        if (session.Original is not null && session.Working is not null)
        {
            changes.AddRange(DiffOps.DiffPlayers(session.Original, session.Working));
        }

        return changes;
    }

    public void ResetPlayer(PlayerSession session)
    {
        session.Working = session.Original is not null
            ? PlayerBlobCodec.Parse(session.OriginalBlob, session.Record.WorldVersion)
            : null;
        session.IsDead = session.OriginalIsDead;
    }

    public void ResetAll()
    {
        foreach (PlayerSession session in Sessions)
        {
            ResetPlayer(session);
        }
    }

    public byte[] Export()
    {
        if (Database is null)
        {
            throw new InvalidOperationException("No database is open.");
        }

        foreach (PlayerSession session in Sessions)
        {
            if (!IsModified(session)) continue;

            byte[] blob = CurrentBlob(session);
            PlayerRecord updated = session.Record with
            {
                Data = blob,
                IsDead = session.IsDead
            };

            if (session.Working is not null)
            {
                updated = updated with
                {
                    X = session.Working.MovingObject.X,
                    Y = session.Working.MovingObject.Y,
                    Z = session.Working.MovingObject.Z,
                    Name = session.Working.Descriptor is { } desc
                        ? $"{desc.Forename} {desc.Surname}".Trim()
                        : updated.Name
                };
            }

            Database.UpdatePlayer(updated);
            session.Record = updated;
        }

        return Database.Export();
    }

    public void MarkSaved(long? fileSize = null)
    {
        foreach (PlayerSession session in Sessions)
        {
            if (!IsModified(session)) continue;
            session.CommitSaved(CurrentBlob(session));
        }

        if (fileSize.HasValue)
        {
            FileSize = fileSize.Value;
        }
    }

    public void Dispose() => Close();
}
