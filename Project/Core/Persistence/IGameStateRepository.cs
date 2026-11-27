using App.Core.Characters;

namespace App.Core.Persistence;

public interface IGameStateRepository
{
    void SaveGameState(string saveName, GameConfig config);
    GameConfig? LoadGameState(string saveName);
    IReadOnlyList<string> ListSaveNames();
}

public class InMemoryGameStateRepository : IGameStateRepository
{
    private readonly Dictionary<string, GameConfig> _store = new(StringComparer.OrdinalIgnoreCase);

    public void SaveGameState(string saveName, GameConfig config)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(saveName);
        ArgumentNullException.ThrowIfNull(config);
        config.ConfigName = saveName;
        config.LastSavedAt = DateTime.UtcNow;
        _store[saveName] = config;
    }

    public GameConfig? LoadGameState(string saveName)
    {
        if (string.IsNullOrWhiteSpace(saveName))
        {
            return _store.Values.LastOrDefault();
        }
        return _store.TryGetValue(saveName, out var cfg) ? cfg : null;
    }

    public IReadOnlyList<string> ListSaveNames() => _store.Keys.ToList();
}
