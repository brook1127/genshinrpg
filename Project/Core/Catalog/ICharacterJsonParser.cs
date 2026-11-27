namespace App.Core.Catalog;

public interface ICharacterJsonParser
{
    IReadOnlyList<string> ParseCharacterIds(string json);
    CatalogCharacterModel ParseCharacter(string json, string? id = null);
    IReadOnlyList<CatalogCharacterModel> ParseCharacterArray(string json);
}
