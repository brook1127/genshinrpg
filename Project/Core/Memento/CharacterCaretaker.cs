using App.Core.Characters;

namespace App.Core.Memento;

public class CharacterCaretaker
{
    private readonly Stack<CharacterMemento> _history = new();

    public CharacterMemento Backup(Character character)
    {
        var memento = character.Save();
        _history.Push(memento);
        return memento;
    }

    public bool Undo(Character character)
    {
        if (_history.Count == 0) return false;

        var memento = _history.Pop();
        character.Restore(memento);
        return true;
    }

    public int SnapshotsCount => _history.Count;

    public void Clear() => _history.Clear();
}
