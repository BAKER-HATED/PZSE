namespace PZSE.Client.Trace;

public sealed class TraceNode
{
    public string Name { get; init; } = "";
    public string Type { get; init; } = "";

    public int Offset { get; set; }
    public int Size { get; set; }

    public object? Value { get; init; }

    public string? Source { get; init; }
    public string? Condition { get; init; }

    public List<TraceNode> Children { get; } = [];

    public bool IsScope => Type == "block";
}