using PZSE.Core.Save;

namespace PZSE.Tests;

internal static class TestHelpers
{
    public static string SampleDbPath => Path.Combine(AppContext.BaseDirectory, "Fixtures", "players.db");

    public static byte[] ReadSampleDatabase() => File.ReadAllBytes(SampleDbPath);

    public static PlayersDatabase OpenSampleDatabase() => PlayersDatabase.Open(ReadSampleDatabase());

    public static int FirstDifference(ReadOnlySpan<byte> a, ReadOnlySpan<byte> b)
    {
        int limit = Math.Min(a.Length, b.Length);
        for (int i = 0; i < limit; i++)
        {
            if (a[i] != b[i]) return i;
        }
        return a.Length == b.Length ? -1 : limit;
    }

    public static string ToHex(ReadOnlySpan<byte> bytes, int start = 0, int? length = null)
    {
        int len = length ?? (bytes.Length - start);
        int end = Math.Min(bytes.Length, start + len);
        return Convert.ToHexString(bytes.Slice(start, Math.Max(0, end - start))).ToLowerInvariant();
    }
}
