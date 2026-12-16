using Microsoft.Data.Sqlite;

namespace PZSE.Core.Save;

public enum PlayerTable
{
    LocalPlayers,
    NetworkPlayers
}

public static class PlayerTableExtensions
{
    public static string ToSqlName(this PlayerTable table) => table switch
    {
        PlayerTable.LocalPlayers => "localPlayers",
        PlayerTable.NetworkPlayers => "networkPlayers",
        _ => throw new ArgumentOutOfRangeException(nameof(table))
    };
}

public sealed record PlayerRecord
{
    public required PlayerTable Table { get; init; }
    public required int Id { get; init; }
    public string? Name { get; init; }
    public string? World { get; init; }
    public string? Username { get; init; }
    public int? PlayerIndex { get; init; }
    public string? SteamId { get; init; }
    public int? Wx { get; init; }
    public int? Wy { get; init; }
    public float X { get; init; }
    public float Y { get; init; }
    public float Z { get; init; }
    public int WorldVersion { get; init; }
    public bool IsDead { get; init; }
    public required byte[] Data { get; init; }
}

public sealed record ColumnInfo(string Name, string Type, bool NotNull, bool PrimaryKey);

public sealed record TableInfo(string Name, string Sql, IReadOnlyList<ColumnInfo> Columns, int RowCount);

public sealed record IndexInfo(string Name, string Table, string? Sql);

public sealed record DatabaseInfo(IReadOnlyList<TableInfo> Tables, IReadOnlyList<IndexInfo> Indexes);

public sealed class PlayersDatabaseException(string message, Exception? innerException = null)
    : Exception(message, innerException);

/// <summary>
/// In-memory SQLite access to Project Zomboid's <c>players.db</c>.
/// Source files on disk are never mutated directly; edits stay in memory until <see cref="Export"/>.
/// </summary>
public sealed class PlayersDatabase : IDisposable
{
    private readonly SqliteConnection _db;
    private bool _disposed;

    public IReadOnlyList<PlayerTable> Tables { get; }

    private PlayersDatabase(SqliteConnection db, IReadOnlyList<PlayerTable> tables)
    {
        _db = db;
        Tables = tables;
    }

    public static PlayersDatabase OpenFile(string filePath)
    {
        byte[] bytes = File.ReadAllBytes(filePath);
        return Open(bytes);
    }

    public static PlayersDatabase Open(byte[] bytes)
    {
        if (bytes.Length < 16 || !System.Text.Encoding.ASCII.GetString(bytes, 0, 16).StartsWith("SQLite format 3\0", StringComparison.Ordinal))
        {
            throw new PlayersDatabaseException("This file is not a valid SQLite database.");
        }

        string tempPath = Path.Combine(Path.GetTempPath(), $"pzse_open_{Guid.NewGuid():N}.db");
        SqliteConnection? memory = null;

        try
        {
            File.WriteAllBytes(tempPath, bytes);

            var srcBuilder = new SqliteConnectionStringBuilder
            {
                DataSource = tempPath,
                Mode = SqliteOpenMode.ReadOnly,
                Pooling = false
            };

            memory = new SqliteConnection("Data Source=:memory:");
            memory.Open();

            using (var source = new SqliteConnection(srcBuilder.ToString()))
            {
                source.Open();
                source.BackupDatabase(memory);
            }

            List<string> tableNames = QueryStrings(memory, "SELECT name FROM sqlite_master WHERE type = 'table'");
            var tables = new List<PlayerTable>();
            if (tableNames.Contains("localPlayers", StringComparer.Ordinal)) tables.Add(PlayerTable.LocalPlayers);
            if (tableNames.Contains("networkPlayers", StringComparer.Ordinal)) tables.Add(PlayerTable.NetworkPlayers);

            if (tables.Count == 0)
            {
                throw new PlayersDatabaseException(
                    "This SQLite database has no localPlayers or networkPlayers table, so it is not a Project Zomboid players.db file.");
            }

            return new PlayersDatabase(memory, tables);
        }
        catch (PlayersDatabaseException)
        {
            memory?.Dispose();
            throw;
        }
        catch (SqliteException ex)
        {
            memory?.Dispose();
            throw new PlayersDatabaseException($"This file is not a valid SQLite database ({ex.Message}).", ex);
        }
        catch (Exception ex)
        {
            memory?.Dispose();
            throw new PlayersDatabaseException($"Failed to open database: {ex.Message}", ex);
        }
        finally
        {
            try
            {
                if (File.Exists(tempPath)) File.Delete(tempPath);
            }
            catch
            {
                // Best-effort temp cleanup.
            }
        }
    }

    public DatabaseInfo Describe()
    {
        EnsureNotDisposed();

        var tables = new List<TableInfo>();
        using (SqliteCommand cmd = _db.CreateCommand())
        {
            cmd.CommandText = "SELECT name, sql FROM sqlite_master WHERE type = 'table' ORDER BY name";
            using SqliteDataReader reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                string name = reader.GetString(0);
                string sql = reader.IsDBNull(1) ? string.Empty : reader.GetString(1);
                tables.Add(new TableInfo(name, sql, [], 0));
            }
        }

        for (int i = 0; i < tables.Count; i++)
        {
            TableInfo t = tables[i];
            string escaped = t.Name.Replace("\"", "\"\"", StringComparison.Ordinal);

            var columns = new List<ColumnInfo>();
            using (SqliteCommand colCmd = _db.CreateCommand())
            {
                colCmd.CommandText = $"PRAGMA table_info(\"{escaped}\")";
                using SqliteDataReader colReader = colCmd.ExecuteReader();
                while (colReader.Read())
                {
                    columns.Add(new ColumnInfo(
                        Name: colReader.GetString(1),
                        Type: colReader.IsDBNull(2) ? string.Empty : colReader.GetString(2),
                        NotNull: colReader.GetInt32(3) != 0,
                        PrimaryKey: colReader.GetInt32(5) != 0));
                }
            }

            int rowCount = 0;
            using (SqliteCommand countCmd = _db.CreateCommand())
            {
                countCmd.CommandText = $"SELECT COUNT(*) FROM \"{escaped}\"";
                object? scalar = countCmd.ExecuteScalar();
                rowCount = scalar is null ? 0 : Convert.ToInt32(scalar);
            }

            tables[i] = t with { Columns = columns, RowCount = rowCount };
        }

        var indexes = new List<IndexInfo>();
        using (SqliteCommand idxCmd = _db.CreateCommand())
        {
            idxCmd.CommandText = "SELECT name, tbl_name, sql FROM sqlite_master WHERE type = 'index' ORDER BY name";
            using SqliteDataReader idxReader = idxCmd.ExecuteReader();
            while (idxReader.Read())
            {
                indexes.Add(new IndexInfo(
                    Name: idxReader.GetString(0),
                    Table: idxReader.GetString(1),
                    Sql: idxReader.IsDBNull(2) ? null : idxReader.GetString(2)));
            }
        }

        return new DatabaseInfo(tables, indexes);
    }

    public List<PlayerRecord> ListPlayers()
    {
        EnsureNotDisposed();

        var records = new List<PlayerRecord>();
        foreach (PlayerTable table in Tables)
        {
            bool isNetwork = table == PlayerTable.NetworkPlayers;
            string columns = isNetwork
                ? "id, world, username, playerIndex, name, steamid, x, y, z, worldversion, data, isDead"
                : "id, name, wx, wy, x, y, z, worldversion, data, isDead";

            using SqliteCommand cmd = _db.CreateCommand();
            cmd.CommandText = $"SELECT {columns} FROM {table.ToSqlName()} ORDER BY id";

            using SqliteDataReader reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                if (isNetwork)
                {
                    records.Add(new PlayerRecord
                    {
                        Table = table,
                        Id = reader.GetInt32(0),
                        World = reader.IsDBNull(1) ? null : reader.GetString(1),
                        Username = reader.IsDBNull(2) ? null : reader.GetString(2),
                        PlayerIndex = reader.IsDBNull(3) ? null : reader.GetInt32(3),
                        Name = reader.IsDBNull(4) ? null : reader.GetString(4),
                        SteamId = reader.IsDBNull(5) ? null : reader.GetString(5),
                        Wx = null,
                        Wy = null,
                        X = reader.IsDBNull(6) ? 0f : reader.GetFloat(6),
                        Y = reader.IsDBNull(7) ? 0f : reader.GetFloat(7),
                        Z = reader.IsDBNull(8) ? 0f : reader.GetFloat(8),
                        WorldVersion = reader.IsDBNull(9) ? 0 : reader.GetInt32(9),
                        Data = ReadBlob(reader, 10),
                        IsDead = !reader.IsDBNull(11) && reader.GetInt32(11) != 0
                    });
                }
                else
                {
                    records.Add(new PlayerRecord
                    {
                        Table = table,
                        Id = reader.GetInt32(0),
                        Name = reader.IsDBNull(1) ? null : reader.GetString(1),
                        World = null,
                        Username = null,
                        PlayerIndex = null,
                        SteamId = null,
                        Wx = reader.IsDBNull(2) ? null : reader.GetInt32(2),
                        Wy = reader.IsDBNull(3) ? null : reader.GetInt32(3),
                        X = reader.IsDBNull(4) ? 0f : reader.GetFloat(4),
                        Y = reader.IsDBNull(5) ? 0f : reader.GetFloat(5),
                        Z = reader.IsDBNull(6) ? 0f : reader.GetFloat(6),
                        WorldVersion = reader.IsDBNull(7) ? 0 : reader.GetInt32(7),
                        Data = ReadBlob(reader, 8),
                        IsDead = !reader.IsDBNull(9) && reader.GetInt32(9) != 0
                    });
                }
            }
        }

        return records;
    }

    public void UpdatePlayer(PlayerRecord record)
    {
        EnsureNotDisposed();

        using SqliteCommand cmd = _db.CreateCommand();
        if (record.Table == PlayerTable.NetworkPlayers)
        {
            cmd.CommandText =
                "UPDATE networkPlayers SET x = $x, y = $y, z = $z, worldversion = $wv, isDead = $dead, data = $data, name = $name WHERE id = $id";
        }
        else
        {
            cmd.CommandText =
                "UPDATE localPlayers SET wx = $wx, wy = $wy, x = $x, y = $y, z = $z, worldversion = $wv, isDead = $dead, data = $data, name = $name WHERE id = $id";
            cmd.Parameters.AddWithValue("$wx", record.Wx ?? (int)Math.Floor(record.X / 8.0));
            cmd.Parameters.AddWithValue("$wy", record.Wy ?? (int)Math.Floor(record.Y / 8.0));
        }

        cmd.Parameters.AddWithValue("$x", record.X);
        cmd.Parameters.AddWithValue("$y", record.Y);
        cmd.Parameters.AddWithValue("$z", record.Z);
        cmd.Parameters.AddWithValue("$wv", record.WorldVersion);
        cmd.Parameters.AddWithValue("$dead", record.IsDead ? 1 : 0);
        cmd.Parameters.AddWithValue("$data", record.Data);
        cmd.Parameters.AddWithValue("$name", (object?)record.Name ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$id", record.Id);

        cmd.ExecuteNonQuery();
    }

    public byte[] Export()
    {
        EnsureNotDisposed();

        string tempPath = Path.Combine(Path.GetTempPath(), $"pzse_export_{Guid.NewGuid():N}.db");
        try
        {
            var destBuilder = new SqliteConnectionStringBuilder
            {
                DataSource = tempPath,
                Mode = SqliteOpenMode.ReadWriteCreate,
                Pooling = false
            };

            using (var dest = new SqliteConnection(destBuilder.ToString()))
            {
                dest.Open();
                _db.BackupDatabase(dest);
            }

            return File.ReadAllBytes(tempPath);
        }
        finally
        {
            try
            {
                if (File.Exists(tempPath)) File.Delete(tempPath);
            }
            catch
            {
                // Best-effort temp cleanup.
            }
        }
    }

    private static List<string> QueryStrings(SqliteConnection db, string sql)
    {
        var list = new List<string>();
        using SqliteCommand cmd = db.CreateCommand();
        cmd.CommandText = sql;
        using SqliteDataReader reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            if (!reader.IsDBNull(0)) list.Add(reader.GetString(0));
        }
        return list;
    }

    private static byte[] ReadBlob(SqliteDataReader reader, int ordinal)
    {
        if (reader.IsDBNull(ordinal)) return [];
        object raw = reader.GetValue(ordinal);
        if (raw is byte[] bytes) return bytes;
        throw new PlayersDatabaseException("Player data column is not a BLOB.");
    }

    private void EnsureNotDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _db.Dispose();
    }
}
