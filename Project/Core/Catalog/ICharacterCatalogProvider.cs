namespace App.Core.Catalog;

public interface ICharacterCatalogProvider
{
    IReadOnlyList<string> GetAvailableIds();
    string? GetRawCharacterJson(string id);
    CatalogCharacterModel? GetCharacter(string id);
    IReadOnlyList<CatalogCharacterModel> GetAllCharacters();
}
