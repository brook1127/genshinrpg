using App.Infra.Session;

namespace Genshin.Gui.ViewModels;

public sealed class SaveSlotViewModel
{
    public SaveSlotInfo Slot { get; }

    public string SaveName => Slot.SaveName;
    public string DisplayTitle => Slot.DisplayTitle;
    public string SummaryLine => Slot.SummaryLine;
    public bool IsLastSave => Slot.IsLastSave;
    public bool IsBattleActive => Slot.IsBattleActive;
    public int CharactersCount => Slot.CharactersCount;
    public int TurnsCount => Slot.TurnsCount;
    public DateTime LastModifiedLocal => Slot.LastModifiedLocal;

    public SaveSlotViewModel(SaveSlotInfo slot)
    {
        Slot = slot ?? throw new ArgumentNullException(nameof(slot));
    }

    public override string ToString() => DisplayTitle;
}
