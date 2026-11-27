namespace App.Core.Combat;

public record TurnActionRecord(
    int TurnNumber,
    int StepIndex,
    string ActorName,
    string TargetName,
    ActionId ActionId,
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
