using System.Collections.Generic;
using PGEdit.Avalonia.Models;

namespace PGEdit.Avalonia.Services;

/// <summary>
/// 單筆與整批儲存都各佔一次復原紀錄，最多保留 100 步。
/// </summary>
public sealed class UndoRedoService
{
    public sealed record Entry(UnitDto[] Before, UnitDto[] After)
    {
        public int Index { get; init; } = Before[0].Index;
        public Entry(int index, UnitDto before, UnitDto after) : this(new[] { before }, new[] { after })
        {
            Index = index;
        }
    }

    private readonly LinkedList<Entry> _undo = new();
    private readonly Stack<Entry> _redo = new();
    private const int MaxDepth = 100;

    public bool CanUndo => _undo.Count > 0;
    public bool CanRedo => _redo.Count > 0;

    public void Push(Entry entry)
    {
        _undo.AddLast(entry);
        _redo.Clear();
        if (_undo.Count > MaxDepth) _undo.RemoveFirst();
    }

    public Entry? Undo()
    {
        if (_undo.Count == 0) return null;
        var e = _undo.Last!.Value;
        _undo.RemoveLast();
        _redo.Push(e);
        return e;
    }

    public Entry? Redo()
    {
        if (_redo.Count == 0) return null;
        var e = _redo.Pop();
        _undo.AddLast(e);
        return e;
    }

    public void Clear()
    {
        _undo.Clear();
        _redo.Clear();
    }
}
