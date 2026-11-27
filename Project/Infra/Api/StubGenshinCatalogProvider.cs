using System.Reflection;
using App.Core.Catalog;

namespace App.Infra.Api;

public class StubGenshinCatalogProvider : ICharacterCatalogProvider
{
    private readonly ICharacterJsonParser _parser;
    private readonly Dictionary<string, string> _rawCache = new(StringComparer.OrdinalIgnoreCase);

    public StubGenshinCatalogProvider(ICharacterJsonParser? parser = null)
    {
        _parser = parser ?? new GenshinCharacterJsonParser();
        LoadEmbeddedSamples();
    }

    public IReadOnlyList<string> GetAvailableIds() => _rawCache.Keys.OrderBy(k => k).ToList();

    public string? GetRawCharacterJson(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return null;

        return _rawCache.TryGetValue(id.Trim(), out var json) ? json : null;
    }

    public CatalogCharacterModel? GetCharacter(string id)
    {
        var json = GetRawCharacterJson(id);
        return json != null ? _parser.ParseCharacter(json, id.Trim().ToLowerInvariant()) : null;
    }

    public IReadOnlyList<CatalogCharacterModel> GetAllCharacters()
    {
        return GetAvailableIds()
            .Select(GetCharacter)
            .Where(c => c != null)
            .Cast<CatalogCharacterModel>()
            .ToList();
    }

    private void LoadEmbeddedSamples()
    {
        var assembly = typeof(StubGenshinCatalogProvider).Assembly;
        var resourceNames = assembly.GetManifestResourceNames()
            .Where(n => n.Contains(".SampleData.", StringComparison.OrdinalIgnoreCase) && n.EndsWith(".json", StringComparison.OrdinalIgnoreCase));

        foreach (var resName in resourceNames)
        {
            var filePart = resName.Split('.').Reverse().Skip(1).FirstOrDefault();
            if (string.IsNullOrWhiteSpace(filePart) || filePart.Equals("characters", StringComparison.OrdinalIgnoreCase))
                continue;

            using var stream = assembly.GetManifestResourceStream(resName);
            if (stream == null) continue;
            using var reader = new StreamReader(stream);
            _rawCache[filePart.ToLowerInvariant()] = reader.ReadToEnd();
        }
    }
}
