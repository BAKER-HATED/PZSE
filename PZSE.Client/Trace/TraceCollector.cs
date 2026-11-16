using System;
using System.Collections.Generic;
using System.Text;

namespace PZSE.Client.Trace;

public sealed class TraceCollector
{
    public TraceNode Root { get; } = new()
    {
        Name = "players.db BLOB",
        Type = "block",
        Offset = 0
    };

    private readonly Stack<TraceNode> _stack = new();

    private string? _pendingName;
    private string? _pendingSource;
    private string? _pendingCondition;

    private int _anonymous;

    public TraceCollector()
    {
        _stack.Push(Root);
    }

    public void Label(string name, string? source = null, string? condition = null)
    {
        _pendingName = name;
        _pendingSource = source;
        _pendingCondition = condition;
    }

    public void BeginScope(string name, int offset, string? source = null, string? condition = null)
    {
        var node = new TraceNode
        {
            Name = name,
            Type = "block",
            Offset = offset,
            Source = source,
            Condition = condition
        };

        _stack.Peek().Children.Add(node);
        _stack.Push(node);

        ClearPending();
    }

    public void EndScope(int offset)
    {
        if (_stack.Count <= 1) return;
        TraceNode node = _stack.Pop();
        node.Size = offset - node.Offset;
    }

    public void Record(string type, int offset, int size, object? value)
    {
        var node = new TraceNode
        {
            Name = _pendingName ?? $"<unnamed {_anonymous++}>",
            Type = type,
            Offset = offset,
            Size = size,
            Value = value,
            Source = _pendingSource,
            Condition = _pendingCondition
        };

        _stack.Peek().Children.Add(node);

        ClearPending();
    }

    public TraceNode Finish(int totalSize)
    {
        while (_stack.Count > 1)
        {
            EndScope(totalSize);
        }

        Root.Size = totalSize;

        return Root;
    }

    private void ClearPending()
    {
        _pendingName = null;
        _pendingSource = null;
        _pendingCondition = null;
    }
}