using App.Core.Characters;
using App.Core.Memento;
using Xunit;

namespace Tests.Patterns;

public class MementoPatternTests
{
    [Fact]
    public void Save_ShouldCaptureCurrentCharacterStateInImmutableMemento()
    {

        var character = new Character("Герой", 120, 30, 0.15);
        character.AddAbility(new Ability("Вогняна стріла", 40));
        character.AddItem(new Item("Щит мужності", 20, 5));

        var memento = character.Save();

        Assert.Equal("Герой", memento.Name);
        Assert.Equal(140, memento.Health);
        Assert.Equal(35, memento.Power);
        Assert.Equal(0.15, memento.Resistance);
        Assert.Single(memento.Abilities);
        Assert.Equal("Вогняна стріла", memento.Abilities[0].Name);
        Assert.Single(memento.Items);
        Assert.Equal("Щит мужності", memento.Items[0].Name);
    }

    [Fact]
    public void Restore_ShouldRevertCharacterStateToSnapshot()
    {

        var character = new Character("Маг", 90, 40, 0.05);
        character.AddAbility(new Ability("Телепорт", 10));
        var initialMemento = character.Save();

        character.TakeDamage(50);
        character.AddItem(new Item("Книга таємниць", 10, 20));
        character.AddAbility(new Ability("Армагеддон", 100));

        Assert.Equal(50, character.Health);
        Assert.Equal(60, character.Power);
        Assert.Equal(2, character.Abilities.Count);

        character.Restore(initialMemento);

        Assert.Equal(90, character.Health);
        Assert.Equal(40, character.Power);
        Assert.Single(character.Abilities);
        Assert.Equal("Телепорт", character.Abilities[0].Name);
        Assert.Empty(character.Items);
    }

    [Fact]
    public void CharacterCaretaker_BackupAndUndo_ShouldMaintainHistoryStack()
    {

        var caretaker = new CharacterCaretaker();
        var character = new Character("Лицар", 100, 25);

        caretaker.Backup(character);

        character.AddItem(new Item("Сталевий меч", 0, 15));
        caretaker.Backup(character);

        character.TakeDamage(80);
        Assert.Equal(20, character.Health);
        Assert.Equal(40, character.Power);

        var undo1Result = caretaker.Undo(character);
        Assert.True(undo1Result);
        Assert.Equal(100, character.Health);
        Assert.Equal(40, character.Power);
        Assert.Single(character.Items);

        var undo2Result = caretaker.Undo(character);
        Assert.True(undo2Result);
        Assert.Equal(100, character.Health);
        Assert.Equal(25, character.Power);
        Assert.Empty(character.Items);

        var undo3Result = caretaker.Undo(character);
        Assert.False(undo3Result);
        Assert.Equal(0, caretaker.SnapshotsCount);
    }
}
