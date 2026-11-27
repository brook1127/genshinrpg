namespace App.Infra.Data;

public record StatusEffectData(
    string Name,
    int Kind,
    int DurationTurns,
    int RemainingTurns,
    double FlatDamageBonus = 0,
    double ProficiencyBonus = 0,
    double DamageDebility = 0,
    double ArmorMod = 0,
    double ResistanceMod = 0,
    double SpeedMod = 0,
    double DamagePerTurn = 0,
    double HealPerTurn = 0
);

public record CharacterData(
    int Id,
    string Name,
    double Hp,
    double Power,
    double Resistance,
    string? GraphicUrl = null,
    double MaxHp = 0,
    double Armor = 0,
    double Speed = 100,
    double ActionPoints = 0,
    string? StrategyName = null,
    string? Element = null,
    string? Title = null,
    List<StatusEffectData>? ActiveEffects = null,
    bool IsDefending = false,
    string? LocalGraphicPath = null,
    double? StrategyParam = null
);

public record ItemData(
    int Id,
    string Name,
    double HpMod,
    double PowerMod,
    double ArmorMod = 0,
    double SpeedMod = 0,
    double FlatDamageBonus = 0,
    double ProficiencyBonus = 0,
    double ResistancePenetration = 0,
    double ResistanceMod = 0
);

public record AbilityData(
    int Id,
    string Name,
    double Power,
    string? DamageType = null,
    double FlatBonus = 0,
    double ProficiencyBonus = 0,
    double ResistancePenetration = 0,
    double HealAmount = 0,
    bool TargetsSelf = false,
    string? Description = null,
    StatusEffectData? AppliedEffect = null
);

public record TurnActionRecordData(
    int TurnNumber,
    int StepIndex,
    string ActorName,
    string TargetName,
    int ActionId,
    string ActionName,
    string? AbilityName,
    double DamageDealt,
    double HealAmount,
    string? EffectApplied,
    double TargetHealthBefore,
    double TargetHealthAfter,
    string Breakdown,
    DateTime Timestamp
);

public record TurnData(
    int TurnNumber,
    List<string> ParticipantNames,
    List<TurnActionRecordData> History,
    bool IsCompleted,
    List<string>? StatusMessages = null,
    List<string>? ActionQueueNames = null
);

public record ParagraphData(string Content);

public record HeadingData(string Name, int Rank, List<object> Children);
