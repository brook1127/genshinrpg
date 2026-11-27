using App.Core.Characters;
using App.Core.Text;
using App.Infra.Data;
using Xunit;

namespace Tests.Infra.Data;

public class JsonRepositoryManagerTests : IDisposable
{
    private readonly string _testFilePath;

    public JsonRepositoryManagerTests()
    {
        _testFilePath = Path.Combine(Path.GetTempPath(), $"test_repo_{Guid.NewGuid()}.json");
    }

    public void Dispose()
    {
        if (File.Exists(_testFilePath))
        {
            File.Delete(_testFilePath);
        }
    }

    [Fact]
    public void LoadRepository_NonExistentFile_ShouldReturnEmptyRepository()
    {

        var manager = new JsonRepositoryManager(_testFilePath);

        var repo = manager.LoadRepository();

        Assert.NotNull(repo);
        Assert.NotNull(repo.Saves);
        Assert.Empty(repo.Saves);
    }

    [Fact]
    public void MapToCharacterSave_ShouldConvertDomainObjectsToDataModels()
    {

        var manager = new JsonRepositoryManager(_testFilePath);
        var character = new Character("Герой", 120, 25, 0.1);
        character.AddAbility(new Ability("Удар", 15));
        character.AddItem(new Item("Щит", 20, 5));

        var save = manager.MapToCharacterSave("Save1", new[] { character });

        Assert.Equal("Save1", save.SaveName);
        Assert.Single(save.Characters!);
        Assert.Equal("Герой", save.Characters![0].Name);
        Assert.Single(save.Abilities!);
        Assert.Equal("Удар", save.Abilities![0].Name);
        Assert.Single(save.Items!);
        Assert.Equal("Щит", save.Items![0].Name);
    }

    [Fact]
    public void MapToTextSave_ShouldConvertHeadingHierarchy()
    {

        var manager = new JsonRepositoryManager(_testFilePath);
        var root = new Heading("Розділ", 0);
        root.Add(new Paragraph("Вміст"));

        var save = manager.MapToTextSave("DocSave", root);

        Assert.Equal("DocSave", save.SaveName);
        Assert.NotNull(save.TextRoot);
        Assert.Equal("Розділ", save.TextRoot.Name);
        Assert.Single(save.TextRoot.Children);
        Assert.IsType<ParagraphData>(save.TextRoot.Children[0]);
    }

    [Fact]
    public void SaveAndLoadRepository_RoundTrip_ShouldPreserveData()
    {

        var manager = new JsonRepositoryManager(_testFilePath);
        var repo = new Repository();
        var charSave = new CharacterSave { SaveName = "Checkpoint-1" };
        charSave.Characters!.Add(new CharacterData(1, "Тест", 100, 20, 0));
        repo.Saves!["Characters"] = new List<SaveBase> { charSave };

        manager.SaveRepository(repo);
        var loaded = manager.LoadRepository();

        Assert.NotNull(loaded.Saves);
        Assert.True(loaded.Saves.ContainsKey("Characters"));
        Assert.Single(loaded.Saves["Characters"]);
        var loadedCharSave = Assert.IsType<CharacterSave>(loaded.Saves["Characters"][0]);
        Assert.Equal("Checkpoint-1", loadedCharSave.SaveName);
        Assert.Equal("Тест", loadedCharSave.Characters![0].Name);
    }
}
