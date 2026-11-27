using App.Core.Combat;

namespace App.Core.Characters;

public class GameConfig
{
    public string ConfigName { get; set; } = "DefaultSession";
    public List<Character> Characters { get; set; } = [];
    public List<string> ParticipantNames { get; set; } = [];
    public string? PlayerName { get; set; }
    public string? OpponentName { get; set; }
    public int CurrentTurnNumber { get; set; } = 0;
    public int MaxTurns { get; set; } = 50;
    public bool IsTurnBasedActive { get; set; } = false;
    public double DifficultyMultiplier { get; set; } = 1.0;
    public List<Turn> TurnHistory { get; set; } = [];
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime LastSavedAt { get; set; } = DateTime.UtcNow;
}
