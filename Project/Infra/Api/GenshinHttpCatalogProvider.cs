using App.Core.Catalog;

namespace App.Infra.Api;

public class GenshinHttpCatalogProvider : ICharacterCatalogProvider
{
    private readonly HttpClient _httpClient;
    private readonly ICharacterJsonParser _parser;
    private readonly ICharacterCatalogProvider _fallback;
    private readonly string _baseUrl;
    private readonly bool _allowFallback;

    public GenshinHttpCatalogProvider(
        HttpClient? httpClient = null,
        ICharacterJsonParser? parser = null,
        ICharacterCatalogProvider? fallback = null,
        string baseUrl = "https://genshin.jmp.blue",
        bool allowFallback = true)
    {
        _baseUrl = baseUrl.TrimEnd('/');
        _httpClient = httpClient ?? new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        _parser = parser ?? new GenshinCharacterJsonParser(_baseUrl);
        _fallback = fallback ?? new StubGenshinCatalogProvider(_parser);
        _allowFallback = allowFallback;
    }

    public IReadOnlyList<string> GetAvailableIds()
    {
        try
        {
            var json = _httpClient.GetStringAsync($"{_baseUrl}/characters").GetAwaiter().GetResult();
            var ids = _parser.ParseCharacterIds(json);
            if (ids.Count > 0) return ids;
        }
        catch when (_allowFallback)
        {
        }

        return _fallback.GetAvailableIds();
    }

    public string? GetRawCharacterJson(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return null;

        var slug = id.Trim().ToLowerInvariant();
        try
        {
            return _httpClient.GetStringAsync($"{_baseUrl}/characters/{Uri.EscapeDataString(slug)}").GetAwaiter().GetResult();
        }
        catch when (_allowFallback)
        {
            return _fallback.GetRawCharacterJson(slug);
        }
    }

    public CatalogCharacterModel? GetCharacter(string id)
    {
        var json = GetRawCharacterJson(id);
        return json != null ? _parser.ParseCharacter(json, id.Trim().ToLowerInvariant()) : null;
    }

    public IReadOnlyList<CatalogCharacterModel> GetAllCharacters()
    {
        var ids = GetAvailableIds();
        var results = new List<CatalogCharacterModel>();
        foreach (var id in ids.Take(10))
        {
            var c = GetCharacter(id);
            if (c != null) results.Add(c);
        }
        return results;
    }
}
