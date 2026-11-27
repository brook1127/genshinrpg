using System.Text.Json.Serialization;

namespace App.Infra.Data;

[JsonDerivedType(typeof(CharacterSave), typeDiscriminator: "characters")]
[JsonDerivedType(typeof(TextSave), typeDiscriminator: "text")]
[JsonDerivedType(typeof(GameStateSave), typeDiscriminator: "gamestate")]
public abstract class SaveBase
{
    public string? SaveName { get; set; }
    public DateTime LastModified { get; set; } = DateTime.UtcNow;
}

public class CharacterSave : SaveBase
{
    public List<CharacterData>? Characters { get; set; } = [];
    public List<AbilityData>? Abilities { get; set; } = [];
    public List<ItemData>? Items { get; set; } = [];
}

public class TextSave : SaveBase
{
    public HeadingData? TextRoot { get; set; }
}

public class GameStateSave : SaveBase
{
    public string ConfigName { get; set; } = "DefaultSession";
    public string? PlayerName { get; set; }
    public string? OpponentName { get; set; }
    public List<string> ParticipantNames { get; set; } = [];
    public int CurrentTurnNumber { get; set; }
    public int MaxTurns { get; set; } = 50;
    public bool IsTurnBasedActive { get; set; }
    public double DifficultyMultiplier { get; set; } = 1.0;
    public CharacterSave? Roster { get; set; }
    public List<TurnData> Turns { get; set; } = [];
}

public class Repository
{
    public DateTime LastModified { get; set; } = DateTime.UtcNow;
    public string? LastSaveName { get; set; }
    public Dictionary<string, List<SaveBase>>? Saves { get; set; } = new();
}
