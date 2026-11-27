using System.Collections.ObjectModel;
using System.IO;
using System.Windows.Media;
using App.Core.Catalog;
using App.Core.Characters;
using App.Core.Text;
using App.Core.Visitor;
using App.Infra.Api;
using App.Infra.Session;
using Genshin.Gui.Mvvm;
using Genshin.Gui.Services;

namespace Genshin.Gui.ViewModels;

public sealed class MainViewModel : ObservableObject, IDisposable
{
    private readonly RpgAppSession _session;
    private readonly GuiDisplayer _guiDisplayer;
    private readonly GuiInputChannel _inputChannel;
    private readonly IPortraitImageLoader _imageLoader;
    private readonly IUiDispatcher _dispatcher;
    private readonly SemaphoreSlim _commandGate = new(1, 1);

    private readonly List<CatalogCharacterCardViewModel> _allCatalogCards = [];

    private string _catalogSearchQuery = string.Empty;
    private string _selectedElementFilter = "Усі";
    private CatalogCharacterCardViewModel? _selectedCatalogCard;
    private RosterCharacterViewModel? _selectedRosterCharacter;
    private RosterCharacterViewModel? _selectedBattlePlayer;
    private RosterCharacterViewModel? _selectedBattleOpponent;
    private SaveSlotViewModel? _selectedSaveSlot;
    private string _consoleOutput = string.Empty;
    private string _commandInputText = string.Empty;
    private string _saveNameInput = "ManualSave";
    private bool _isInteractiveLoopActive;
    private bool _isWaitingForUserInput;
    private bool _isCatalogBusy;
    private string _catalogStatusText = "Каталог готовий";
    private string _lastSaveNameDisplay = "Немає";
    private string _repositoryPathDisplay = string.Empty;
    private string _activeBattleSummary = "Активний бій відсутній";
    private bool _hasActiveBattlePreview;
    private string _playerBattleName = "-";
    private string _opponentBattleName = "-";
    private string _playerBattleHpText = "0 / 0 HP";
    private string _opponentBattleHpText = "0 / 0 HP";
    private double _playerBattleHpPercent;
    private double _opponentBattleHpPercent;
    private ImageSource? _playerBattlePortrait;
    private ImageSource? _opponentBattlePortrait;
    private int _currentBattleTurnNumber;

    private string _newCharName = string.Empty;
    private string _newCharHp = "120";
    private string _newCharPower = "25";
    private string _newCharArmor = "4";
    private string _newCharSpeed = "120";
    private string _newCharResist = "0.10";
    private string _newCharAbility = "Потужний удар";
    private string _newCharItem = "Бойовий клинок";

    private string _documentPreviewText = string.Empty;
    private string _documentStatsText = string.Empty;
    private string _newParagraphText = string.Empty;
    private string _storageInfoSummary = string.Empty;

    public RpgAppSession Session => _session;
    public GuiDisplayer Displayer => _guiDisplayer;

    public ObservableCollection<CatalogCharacterCardViewModel> FilteredCatalogCards { get; } = [];
    public ObservableCollection<RosterCharacterViewModel> RosterCharacters { get; } = [];
    public ObservableCollection<SaveSlotViewModel> SaveSlots { get; } = [];
    public ObservableCollection<CachedPortraitEntry> CachedPortraitEntries { get; } = [];
    public IReadOnlyList<string> ElementFilters { get; } = ["Усі", "Pyro", "Electro", "Geo", "Hydro", "Cryo"];

    public event Action? ConsoleTextUpdated;
    public Func<string?>? PickPortraitFileDialog { get; set; }
    public Func<string, string?>? PickExportMarkdownFileDialog { get; set; }

    public string CatalogSearchQuery
    {
        get => _catalogSearchQuery;
        set
        {
            if (SetProperty(ref _catalogSearchQuery, value))
                ApplyCatalogFilter();
        }
    }

    public string SelectedElementFilter
    {
        get => _selectedElementFilter;
        set
        {
            if (SetProperty(ref _selectedElementFilter, value))
                ApplyCatalogFilter();
        }
    }

    public CatalogCharacterCardViewModel? SelectedCatalogCard
    {
        get => _selectedCatalogCard;
        set
        {
            if (_selectedCatalogCard != null)
                _selectedCatalogCard.IsSelected = false;

            if (SetProperty(ref _selectedCatalogCard, value))
            {
                if (_selectedCatalogCard != null)
                    _selectedCatalogCard.IsSelected = true;
                RaiseCatalogActionCanExecute();
            }
        }
    }

    public RosterCharacterViewModel? SelectedRosterCharacter
    {
        get => _selectedRosterCharacter;
        set
        {
            if (SetProperty(ref _selectedRosterCharacter, value))
            {
                HealSelectedCharacterCommand.RaiseCanExecuteChanged();
                EquipDefaultItemCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public RosterCharacterViewModel? SelectedBattlePlayer
    {
        get => _selectedBattlePlayer;
        set => SetProperty(ref _selectedBattlePlayer, value);
    }

    public RosterCharacterViewModel? SelectedBattleOpponent
    {
        get => _selectedBattleOpponent;
        set => SetProperty(ref _selectedBattleOpponent, value);
    }

    public SaveSlotViewModel? SelectedSaveSlot
    {
        get => _selectedSaveSlot;
        set
        {
            if (SetProperty(ref _selectedSaveSlot, value))
                RaiseSaveCommandsCanExecute();
        }
    }

    public string ConsoleOutput
    {
        get => _consoleOutput;
        private set
        {
            if (SetProperty(ref _consoleOutput, value))
                ConsoleTextUpdated?.Invoke();
        }
    }

    public string CommandInputText
    {
        get => _commandInputText;
        set => SetProperty(ref _commandInputText, value);
    }

    public string SaveNameInput
    {
        get => _saveNameInput;
        set => SetProperty(ref _saveNameInput, value);
    }

    public bool IsInteractiveLoopActive
    {
        get => _isInteractiveLoopActive;
        private set
        {
            if (SetProperty(ref _isInteractiveLoopActive, value))
            {
                OnPropertyChanged(nameof(InputModeLabel));
                RaiseGameCommandsCanExecute();
                RaiseSaveCommandsCanExecute();
            }
        }
    }

    public bool IsWaitingForUserInput
    {
        get => _isWaitingForUserInput;
        private set
        {
            if (SetProperty(ref _isWaitingForUserInput, value))
            {
                OnPropertyChanged(nameof(InputModeLabel));
                RaiseGameCommandsCanExecute();
            }
        }
    }

    public string InputModeLabel => IsWaitingForUserInput
        ? "Режим: Очікування відповіді у циклі гри (1-9, y/n)"
        : (IsInteractiveLoopActive ? "Режим: Виконання команди..." : "Режим: Готовий до команд (help, play, continue, duel...)");

    public bool IsCatalogBusy
    {
        get => _isCatalogBusy;
        private set
        {
            if (SetProperty(ref _isCatalogBusy, value))
                RaiseCatalogActionCanExecute();
        }
    }

    public string CatalogStatusText
    {
        get => _catalogStatusText;
        private set => SetProperty(ref _catalogStatusText, value);
    }

    public string LastSaveNameDisplay
    {
        get => _lastSaveNameDisplay;
        private set => SetProperty(ref _lastSaveNameDisplay, value);
    }

    public string RepositoryPathDisplay
    {
        get => _repositoryPathDisplay;
        private set => SetProperty(ref _repositoryPathDisplay, value);
    }

    public string ActiveBattleSummary
    {
        get => _activeBattleSummary;
        private set => SetProperty(ref _activeBattleSummary, value);
    }

    public bool HasActiveBattlePreview
    {
        get => _hasActiveBattlePreview;
        private set => SetProperty(ref _hasActiveBattlePreview, value);
    }

    public string PlayerBattleName
    {
        get => _playerBattleName;
        private set => SetProperty(ref _playerBattleName, value);
    }

    public string OpponentBattleName
    {
        get => _opponentBattleName;
        private set => SetProperty(ref _opponentBattleName, value);
    }

    public string PlayerBattleHpText
    {
        get => _playerBattleHpText;
        private set => SetProperty(ref _playerBattleHpText, value);
    }

    public string OpponentBattleHpText
    {
        get => _opponentBattleHpText;
        private set => SetProperty(ref _opponentBattleHpText, value);
    }

    public double PlayerBattleHpPercent
    {
        get => _playerBattleHpPercent;
        private set => SetProperty(ref _playerBattleHpPercent, value);
    }

    public double OpponentBattleHpPercent
    {
        get => _opponentBattleHpPercent;
        private set => SetProperty(ref _opponentBattleHpPercent, value);
    }

    public ImageSource? PlayerBattlePortrait
    {
        get => _playerBattlePortrait;
        private set => SetProperty(ref _playerBattlePortrait, value);
    }

    public ImageSource? OpponentBattlePortrait
    {
        get => _opponentBattlePortrait;
        private set => SetProperty(ref _opponentBattlePortrait, value);
    }

    public int CurrentBattleTurnNumber
    {
        get => _currentBattleTurnNumber;
        private set => SetProperty(ref _currentBattleTurnNumber, value);
    }

    public string NewCharName { get => _newCharName; set => SetProperty(ref _newCharName, value); }
    public string NewCharHp { get => _newCharHp; set => SetProperty(ref _newCharHp, value); }
    public string NewCharPower { get => _newCharPower; set => SetProperty(ref _newCharPower, value); }
    public string NewCharArmor { get => _newCharArmor; set => SetProperty(ref _newCharArmor, value); }
    public string NewCharSpeed { get => _newCharSpeed; set => SetProperty(ref _newCharSpeed, value); }
    public string NewCharResist { get => _newCharResist; set => SetProperty(ref _newCharResist, value); }
    public string NewCharAbility { get => _newCharAbility; set => SetProperty(ref _newCharAbility, value); }
    public string NewCharItem { get => _newCharItem; set => SetProperty(ref _newCharItem, value); }

    public string DocumentPreviewText
    {
        get => _documentPreviewText;
        private set => SetProperty(ref _documentPreviewText, value);
    }

    public string DocumentStatsText
    {
        get => _documentStatsText;
        private set => SetProperty(ref _documentStatsText, value);
    }

    public string NewParagraphText
    {
        get => _newParagraphText;
        set => SetProperty(ref _newParagraphText, value);
    }

    public string StorageInfoSummary
    {
        get => _storageInfoSummary;
        private set => SetProperty(ref _storageInfoSummary, value);
    }

    public RelayCommand RefreshCatalogCommand { get; }
    public RelayCommand CacheAllPortraitsCommand { get; }
    public RelayCommand CacheSelectedPortraitCommand { get; }
    public RelayCommand PickLocalPortraitFileCommand { get; }
    public RelayCommand ClearSelectedPortraitCacheCommand { get; }
    public RelayCommand ImportCatalogCharacterCommand { get; }
    public RelayCommand SelectCatalogCardCommand { get; }

    public RelayCommand SubmitConsoleInputCommand { get; }
    public RelayCommand StartInteractivePlayCommand { get; }
    public RelayCommand ContinueBattleCommand { get; }
    public RelayCommand QuickDuelCommand { get; }
    public RelayCommand SendLoopChoiceCommand { get; }
    public RelayCommand RunQuickCommand { get; }
    public RelayCommand ClearConsoleCommand { get; }

    public RelayCommand RefreshSavesCommand { get; }
    public RelayCommand SaveGameCommand { get; }
    public RelayCommand LoadSelectedSaveCommand { get; }
    public RelayCommand LoadLastSaveCommand { get; }
    public RelayCommand LoadSaveBySlotCommand { get; }
    public RelayCommand ContinueFromSelectedSaveCommand { get; }
    public RelayCommand DeleteSelectedSaveCommand { get; }

    public RelayCommand CreateCustomCharacterCommand { get; }
    public RelayCommand HealSelectedCharacterCommand { get; }
    public RelayCommand EquipDefaultItemCommand { get; }
    public RelayCommand AddJournalParagraphCommand { get; }
    public RelayCommand ExportDocumentMarkdownCommand { get; }
    public RelayCommand RefreshStorageInfoCommand { get; }
    public RelayCommand ClearAllCacheCommand { get; }
    public RelayCommand AutoSaveCommand { get; }

    public MainViewModel(
        string? customDataDir = null,
        IUiDispatcher? dispatcher = null,
        IPortraitImageLoader? imageLoader = null,
        ICharacterCatalogProvider? catalogProviderOverride = null,
        IPortraitCacheService? portraitCacheOverride = null)
    {
        _dispatcher = dispatcher ?? new ImmediateUiDispatcher();
        _imageLoader = imageLoader ?? new WpfPortraitImageLoader();
        _guiDisplayer = new GuiDisplayer(_dispatcher);
        _inputChannel = new GuiInputChannel();

        _guiDisplayer.OutputUpdated += text => ConsoleOutput = text;
        _inputChannel.WaitingStateChanged += waiting => _dispatcher.Invoke(() =>
        {
            IsWaitingForUserInput = waiting;
            if (waiting)
            {
                RefreshRosterAndBattleState();
            }
        });

        _session = new RpgAppSession(
            _guiDisplayer,
            customDataDir: customDataDir,
            inputReader: _inputChannel.ReadLine,
            portraitCache: portraitCacheOverride,
            catalogProvider: catalogProviderOverride);

        _guiDisplayer.Display("Графічний інтерфейс WPF підключено до ядра додатку (Core + Data).");
        _guiDisplayer.Display("Натисніть 'Нова гра (play)', 'Продовжити бій (continue)' або введіть 'help'.");

        RefreshCatalogCommand = new RelayCommand(() => _ = LoadCatalogAsync(forceRefresh: true), () => !IsCatalogBusy);
        CacheAllPortraitsCommand = new RelayCommand(() => _ = CacheAllPortraitsAsync(), () => !IsCatalogBusy && _allCatalogCards.Count > 0);
        CacheSelectedPortraitCommand = new RelayCommand(() => _ = CacheSelectedPortraitAsync(), () => !IsCatalogBusy && SelectedCatalogCard != null);
        PickLocalPortraitFileCommand = new RelayCommand(PickLocalPortraitFile, () => SelectedCatalogCard != null);
        ClearSelectedPortraitCacheCommand = new RelayCommand(ClearSelectedPortraitCache, () => SelectedCatalogCard != null);
        ImportCatalogCharacterCommand = new RelayCommand(ImportCatalogCharacter, param => param is CatalogCharacterCardViewModel || SelectedCatalogCard != null);
        SelectCatalogCardCommand = new RelayCommand(param =>
        {
            if (param is CatalogCharacterCardViewModel card)
                SelectedCatalogCard = card;
        });

        SubmitConsoleInputCommand = new RelayCommand(SubmitConsoleInput);
        StartInteractivePlayCommand = new RelayCommand(() => _ = ExecuteCliCommandAsync("play"), () => !IsInteractiveLoopActive);
        ContinueBattleCommand = new RelayCommand(() => _ = ExecuteCliCommandAsync("continue"), () => !IsInteractiveLoopActive);
        QuickDuelCommand = new RelayCommand(RunQuickDuel, () => !IsInteractiveLoopActive && RosterCharacters.Count >= 2);
        SendLoopChoiceCommand = new RelayCommand(param =>
        {
            if (param is string choice && !string.IsNullOrWhiteSpace(choice))
                SendLoopChoice(choice);
        });
        RunQuickCommand = new RelayCommand(param =>
        {
            if (param is string cmd && !string.IsNullOrWhiteSpace(cmd))
                _ = ExecuteCliCommandAsync(cmd);
        }, _ => !IsInteractiveLoopActive);
        ClearConsoleCommand = new RelayCommand(() => _guiDisplayer.Clear());

        RefreshSavesCommand = new RelayCommand(RefreshSaves);
        SaveGameCommand = new RelayCommand(SaveNamedSnapshot, () => !IsInteractiveLoopActive);
        LoadSelectedSaveCommand = new RelayCommand(() => LoadSaveByName(SelectedSaveSlot?.SaveName), () => !IsInteractiveLoopActive && SelectedSaveSlot != null);
        LoadLastSaveCommand = new RelayCommand(() => LoadSaveByName(null), () => !IsInteractiveLoopActive && SaveSlots.Count > 0);
        LoadSaveBySlotCommand = new RelayCommand(param =>
        {
            if (param is SaveSlotViewModel slot)
            {
                SelectedSaveSlot = slot;
                LoadSaveByName(slot.SaveName);
            }
        }, param => !IsInteractiveLoopActive && param is SaveSlotViewModel);
        ContinueFromSelectedSaveCommand = new RelayCommand(ContinueFromSelectedSave, () => !IsInteractiveLoopActive && SelectedSaveSlot != null);
        DeleteSelectedSaveCommand = new RelayCommand(DeleteSelectedSave, () => !IsInteractiveLoopActive && SelectedSaveSlot != null);

        CreateCustomCharacterCommand = new RelayCommand(CreateCustomCharacter, () => !IsInteractiveLoopActive);
        HealSelectedCharacterCommand = new RelayCommand(HealSelectedCharacter, () => !IsInteractiveLoopActive && SelectedRosterCharacter != null);
        EquipDefaultItemCommand = new RelayCommand(EquipDefaultItem, () => !IsInteractiveLoopActive && SelectedRosterCharacter != null);
        AddJournalParagraphCommand = new RelayCommand(AddJournalParagraph);
        ExportDocumentMarkdownCommand = new RelayCommand(ExportDocumentMarkdown);
        RefreshStorageInfoCommand = new RelayCommand(RefreshStorageAndDocument);
        ClearAllCacheCommand = new RelayCommand(ClearAllCache);
        AutoSaveCommand = new RelayCommand(() =>
        {
            _session.SaveSnapshot("AutoSave");
            RefreshSaves();
            RefreshStorageAndDocument();
        }, () => !IsInteractiveLoopActive);

        RepositoryPathDisplay = _session.RepoManager.FilePath;
        RefreshAllUiState();
    }

    public async Task LoadCatalogAsync(bool forceRefresh = false)
    {
        if (IsCatalogBusy) return;
        IsCatalogBusy = true;
        CatalogStatusText = forceRefresh
            ? "Оновлення каталогу персонажів..."
            : "Завантаження каталогу персонажів...";

        try
        {
            var models = await Task.Run(() =>
            {
                if (forceRefresh && _session.CatalogProvider is CachedCatalogProvider cachedCatalog)
                {
                    cachedCatalog.ClearCatalogCache();
                }

                var ids = _session.CatalogProvider.GetAvailableIds();
                var list = new List<CatalogCharacterModel>();
                foreach (var id in ids)
                {
                    var model = _session.CatalogProvider.GetCharacter(id);
                    if (model != null)
                        list.Add(model);
                }
                return list;
            });

            _allCatalogCards.Clear();
            foreach (var model in models)
            {
                var card = new CatalogCharacterCardViewModel(model);
                card.RefreshPortrait(_session.PortraitCache, _imageLoader);
                card.IsImportedToGame = _session.Game.Characters.Any(c =>
                    string.Equals(c.Name, model.Name, StringComparison.OrdinalIgnoreCase));
                _allCatalogCards.Add(card);
            }

            ApplyCatalogFilter();
            SelectedCatalogCard ??= FilteredCatalogCards.FirstOrDefault();

            var cachedCount = _allCatalogCards.Count(c => c.IsPortraitCached);
            CatalogStatusText = $"У каталозі {_allCatalogCards.Count} персонажів (локально закешовано портретів: {cachedCount})";
            RefreshStorageAndDocument();
            RaiseCatalogActionCanExecute();
        }
        catch (Exception ex)
        {
            CatalogStatusText = $"Помилка завантаження каталогу: {ex.Message}";
            _guiDisplayer.Display($"Помилка каталогу: {ex.Message}");
        }
        finally
        {
            IsCatalogBusy = false;
        }
    }

    public async Task CacheAllPortraitsAsync()
    {
        if (IsCatalogBusy || _allCatalogCards.Count == 0) return;
        IsCatalogBusy = true;
        CatalogStatusText = "Буферизація портретів з каталогу...";

        try
        {
            var results = await Task.Run(() =>
            {
                var list = new List<(CatalogCharacterCardViewModel Card, PortraitFetchResult Result)>();
                foreach (var card in _allCatalogCards)
                {
                    var res = _session.PortraitCache.GetOrDownloadPortrait(card.Id, card.PortraitUrl, "portrait");
                    list.Add((card, res));
                }
                return list;
            });

            int ok = 0;
            int hits = 0;
            foreach (var (card, res) in results)
            {
                if (res.Success)
                {
                    ok++;
                    if (res.FromCache) hits++;
                    card.Model.LocalPortraitPath = res.LocalFilePath;
                    var gameChar = _session.Game.Characters.FirstOrDefault(c =>
                        string.Equals(c.Name, card.Name, StringComparison.OrdinalIgnoreCase));
                    if (gameChar != null)
                        gameChar.LocalGraphicPath = res.LocalFilePath;
                }
                card.RefreshPortrait(_session.PortraitCache, _imageLoader);
            }

            if (ok == 0)
            {
                var firstErr = results.FirstOrDefault().Result?.ErrorMessage ?? "Сервер недоступний";
                CatalogStatusText = $"Сервер портретів недоступний ({firstErr}) - використовуються офлайн-портрети.";
                _guiDisplayer.Display($"[Кеш] Не вдалося завантажити портрети по HTTP ({firstErr}). Використовуються вбудовані офлайн-портрети.");
            }
            else
            {
                CatalogStatusText = $"Закешовано портретів: {ok}/{results.Count} (з буфера: {hits}, завантажено: {ok - hits}).";
                _guiDisplayer.Display($"[Кеш] {CatalogStatusText}");
            }

            RefreshRosterAndBattleState();
            RefreshStorageAndDocument();
        }
        finally
        {
            IsCatalogBusy = false;
        }
    }

    public async Task CacheSelectedPortraitAsync()
    {
        var card = SelectedCatalogCard;
        if (card == null || IsCatalogBusy) return;

        IsCatalogBusy = true;
        CatalogStatusText = $"Кешування портрета {card.Name}...";
        try
        {
            var res = await Task.Run(() =>
                _session.PortraitCache.GetOrDownloadPortrait(card.Id, card.PortraitUrl, "portrait"));

            if (res.Success)
            {
                card.Model.LocalPortraitPath = res.LocalFilePath;
                var gameChar = _session.Game.Characters.FirstOrDefault(c =>
                    string.Equals(c.Name, card.Name, StringComparison.OrdinalIgnoreCase));
                if (gameChar != null)
                    gameChar.LocalGraphicPath = res.LocalFilePath;

                var tag = res.FromCache ? "з локального кешу" : "завантажено по HTTP";
                CatalogStatusText = $"Портрет {card.Name} ({tag}): {res.LocalFilePath}";
                _guiDisplayer.Display($"[Кеш] {CatalogStatusText}");
            }
            else
            {
                CatalogStatusText = $"Не вдалося завантажити {card.Name}: {res.ErrorMessage} (активний офлайн-портрет).";
                _guiDisplayer.Display($"[Кеш] {CatalogStatusText}");
            }

            card.RefreshPortrait(_session.PortraitCache, _imageLoader);
            RefreshRosterAndBattleState();
            RefreshStorageAndDocument();
        }
        finally
        {
            IsCatalogBusy = false;
        }
    }

    private void PickLocalPortraitFile()
    {
        var card = SelectedCatalogCard;
        if (card == null) return;

        var selectedPath = PickPortraitFileDialog?.Invoke();
        if (string.IsNullOrWhiteSpace(selectedPath) || !File.Exists(selectedPath))
            return;

        var res = _session.PortraitCache.GetOrDownloadPortrait(card.Id, selectedPath, "portrait", forceRefresh: true);
        if (res.Success)
        {
            card.Model.LocalPortraitPath = res.LocalFilePath;
            var gameChar = _session.Game.Characters.FirstOrDefault(c =>
                string.Equals(c.Name, card.Name, StringComparison.OrdinalIgnoreCase));
            if (gameChar != null)
                gameChar.LocalGraphicPath = res.LocalFilePath;

            card.RefreshPortrait(_session.PortraitCache, _imageLoader);
            CatalogStatusText = $"Локальний портрет для {card.Name} збережено в кеш: {res.LocalFilePath}";
            _guiDisplayer.Display($"[Кеш] {CatalogStatusText}");
            RefreshRosterAndBattleState();
            RefreshStorageAndDocument();
        }
        else
        {
            CatalogStatusText = res.ErrorMessage ?? "Не вдалося зберегти портрет.";
            _guiDisplayer.Display($"[Помилка] {CatalogStatusText}");
        }
    }

    private void ClearSelectedPortraitCache()
    {
        var card = SelectedCatalogCard;
        if (card == null) return;

        var removed = _session.PortraitCache.ClearCache(card.Id);
        card.Model.LocalPortraitPath = null;
        card.RefreshPortrait(_session.PortraitCache, _imageLoader);
        CatalogStatusText = $"Видалено кешованих файлів для {card.Name}: {removed}.";
        _guiDisplayer.Display($"[Кеш] {CatalogStatusText}");
        RefreshStorageAndDocument();
    }

    public void ImportCatalogCharacter(object? parameter)
    {
        var card = parameter as CatalogCharacterCardViewModel ?? SelectedCatalogCard;
        if (card == null) return;

        var existing = _session.Game.Characters.FirstOrDefault(c =>
            string.Equals(c.Name, card.Name, StringComparison.OrdinalIgnoreCase));
        if (existing != null)
        {
            card.IsImportedToGame = true;
            _guiDisplayer.Display($"[Каталог] Персонаж '{card.Name}' уже є в грі.");
            return;
        }

        var character = _session.Game.ImportCatalogCharacter(card.Model, notifyDisplayer: true);
        _session.AttachCharacterObserver(character);

        var cachedPath = _session.PortraitCache.GetCachedPortraitPath(card.Id, "portrait");
        if (!string.IsNullOrWhiteSpace(cachedPath))
            character.LocalGraphicPath = cachedPath;

        _session.MarkDirty();
        card.IsImportedToGame = true;
        CatalogStatusText = $"Персонажа '{card.Name}' імпортовано в ростер гри.";
        RefreshRosterAndBattleState();
    }

    public async Task ExecuteCliCommandAsync(string rawCommand)
    {
        if (string.IsNullOrWhiteSpace(rawCommand))
            return;

        await _commandGate.WaitAsync();
        _dispatcher.Invoke(() => IsInteractiveLoopActive = true);

        try
        {
            await Task.Run(() =>
            {
                _guiDisplayer.Display($"> {rawCommand}");
                _session.Cli.ExecCommand(rawCommand);
            });
        }
        catch (OperationCanceledException)
        {
            _guiDisplayer.Display("[Система] Виконання перервано при закритті.");
        }
        catch (Exception ex)
        {
            _guiDisplayer.Display($"[Помилка] {ex.Message}");
        }
        finally
        {
            _dispatcher.Invoke(() =>
            {
                IsInteractiveLoopActive = false;
                IsWaitingForUserInput = false;
                RefreshAllUiState();
            });
            _commandGate.Release();
        }
    }

    public void SubmitConsoleInput()
    {
        var text = CommandInputText?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(text))
            return;

        CommandInputText = string.Empty;

        if (IsInteractiveLoopActive)
        {
            _guiDisplayer.Display($"> {text}");
            _inputChannel.SubmitInput(text);
            return;
        }

        if (string.Equals(text, "clear", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(text, "cls", StringComparison.OrdinalIgnoreCase))
        {
            _guiDisplayer.Clear();
            return;
        }

        _ = ExecuteCliCommandAsync(text);
    }

    public void SendLoopChoice(string choice)
    {
        if (IsInteractiveLoopActive && IsWaitingForUserInput)
        {
            _guiDisplayer.Display($"> {choice}");
            _inputChannel.SubmitInput(choice);
            return;
        }

        _guiDisplayer.Display("[Підказка] Зараз немає активного запиту. Запустіть 'Нова гра (play)' або 'Продовжити бій (continue)'.");
    }

    private void RunQuickDuel()
    {
        var p1 = SelectedBattlePlayer?.Character ?? _session.Game.Characters.ElementAtOrDefault(0);
        var p2 = SelectedBattleOpponent?.Character ?? _session.Game.Characters.ElementAtOrDefault(1);
        if (p1 == null || p2 == null || ReferenceEquals(p1, p2))
        {
            _guiDisplayer.Display("[Увага] Оберіть двох різних персонажів для дуелі.");
            return;
        }

        _ = ExecuteCliCommandAsync($"duel \"{p1.Name}\" \"{p2.Name}\"");
    }

    public void SaveNamedSnapshot()
    {
        var name = string.IsNullOrWhiteSpace(SaveNameInput)
            ? $"Save-{DateTime.Now:HHmmss}"
            : SaveNameInput.Trim();

        _session.SaveSnapshot(name);
        RefreshSaves();
        RefreshStorageAndDocument();
        SelectedSaveSlot = SaveSlots.FirstOrDefault(s =>
            string.Equals(s.SaveName, name, StringComparison.OrdinalIgnoreCase));
    }

    public void LoadSaveByName(string? saveName)
    {
        if (IsInteractiveLoopActive)
        {
            _guiDisplayer.Display("[Увага] Спершу завершіть або призупиніть поточний діалог бою (кнопка '9: Пауза і вихід').");
            return;
        }

        if (_session.LoadSave(saveName))
        {
            RefreshAllUiState();
        }
    }

    public void ContinueFromSelectedSave()
    {
        var slot = SelectedSaveSlot;
        if (slot == null || IsInteractiveLoopActive) return;

        _ = ExecuteCliCommandAsync($"continue \"{slot.SaveName}\"");
    }

    public void DeleteSelectedSave()
    {
        var slot = SelectedSaveSlot;
        if (slot == null || IsInteractiveLoopActive) return;

        if (_session.DeleteSave(slot.SaveName))
        {
            RefreshSaves();
            RefreshStorageAndDocument();
        }
    }

    private void CreateCustomCharacter()
    {
        var name = NewCharName.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            _guiDisplayer.Display("[Помилка] Введіть ім'я нового персонажа.");
            return;
        }

        if (!double.TryParse(NewCharHp.Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var hp) || hp <= 0)
            hp = 120;
        if (!double.TryParse(NewCharPower.Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var power) || power <= 0)
            power = 25;
        if (!double.TryParse(NewCharArmor.Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var armor) || armor < 0)
            armor = 4;
        if (!double.TryParse(NewCharSpeed.Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var speed) || speed < 10)
            speed = 120;
        if (!double.TryParse(NewCharResist.Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var resist))
            resist = 0.10;
        resist = Math.Clamp(resist, 0, 0.9);

        var cmd = $"create --name \"{name}\" --hp {hp:F0} --power {power:F0} --armor {armor:F0} --speed {speed:F0} --resist {resist.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)}";
        if (!string.IsNullOrWhiteSpace(NewCharAbility))
            cmd += $" --ability \"{NewCharAbility.Trim()}\"";
        if (!string.IsNullOrWhiteSpace(NewCharItem))
            cmd += $" --item \"{NewCharItem.Trim()}\"";

        NewCharName = string.Empty;
        _ = ExecuteCliCommandAsync(cmd);
    }

    private void HealSelectedCharacter()
    {
        if (SelectedRosterCharacter == null) return;
        _ = ExecuteCliCommandAsync($"heal \"{SelectedRosterCharacter.Name}\" --amount 35");
    }

    private void EquipDefaultItem()
    {
        if (SelectedRosterCharacter == null) return;
        _ = ExecuteCliCommandAsync($"equip \"{SelectedRosterCharacter.Name}\" --item \"Рунічний талісман\" --hp 15 --power 5 --armor 2");
    }

    private void AddJournalParagraph()
    {
        var text = NewParagraphText?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(text)) return;

        var targetContainer = _session.Document.Root.Children.OfType<Heading>().FirstOrDefault() ?? _session.Document.Root;
        targetContainer.Add(new Paragraph(text));
        NewParagraphText = string.Empty;
        _session.MarkDirty();
        _guiDisplayer.Display($"[Журнал] Додано запис: {text}");
        RefreshStorageAndDocument();
    }

    private void ExportDocumentMarkdown()
    {
        var defaultPath = Path.Combine(_session.StoragePaths.BaseDirectory, "journal_export.md");
        var targetPath = PickExportMarkdownFileDialog?.Invoke(defaultPath) ?? defaultPath;
        if (string.IsNullOrWhiteSpace(targetPath))
            return;

        _ = ExecuteCliCommandAsync($"export \"{targetPath}\"");
    }

    private void ClearAllCache()
    {
        var removedPortraits = _session.PortraitCache.ClearCache();
        int removedCatalog = 0;
        if (_session.CatalogProvider is CachedCatalogProvider cachedCatalog)
            removedCatalog = cachedCatalog.ClearCatalogCache();

        foreach (var card in _allCatalogCards)
        {
            card.Model.LocalPortraitPath = null;
            card.RefreshPortrait(_session.PortraitCache, _imageLoader);
        }

        _guiDisplayer.Display($"[Кеш] Очищено локальний кеш (портретів: {removedPortraits}, JSON: {removedCatalog}).");
        RefreshRosterAndBattleState();
        RefreshStorageAndDocument();
    }

    public void RefreshAllUiState()
    {
        RefreshRosterAndBattleState();
        RefreshSaves();
        RefreshCatalogImportFlags();
        RefreshStorageAndDocument();
    }

    public void RefreshSaves()
    {
        var prevSelectedName = SelectedSaveSlot?.SaveName;
        var slots = _session.GetAvailableSaves();
        SaveSlots.Clear();
        foreach (var slot in slots)
        {
            SaveSlots.Add(new SaveSlotViewModel(slot));
        }

        LastSaveNameDisplay = _session.RepoManager.GetLastSaveName() ?? "Немає";
        SelectedSaveSlot = !string.IsNullOrWhiteSpace(prevSelectedName)
            ? SaveSlots.FirstOrDefault(s => string.Equals(s.SaveName, prevSelectedName, StringComparison.OrdinalIgnoreCase)) ?? SaveSlots.FirstOrDefault()
            : SaveSlots.FirstOrDefault(s => s.IsLastSave) ?? SaveSlots.FirstOrDefault();

        RaiseSaveCommandsCanExecute();
    }

    public void RefreshRosterAndBattleState()
    {
        var prevSelectedName = SelectedRosterCharacter?.Name;
        var prevPlayerName = SelectedBattlePlayer?.Name;
        var prevOpponentName = SelectedBattleOpponent?.Name;

        RosterCharacters.Clear();
        foreach (var c in _session.Game.Characters)
        {
            RosterCharacters.Add(new RosterCharacterViewModel(c, _session.PortraitCache, _imageLoader));
        }

        SelectedRosterCharacter = !string.IsNullOrWhiteSpace(prevSelectedName)
            ? RosterCharacters.FirstOrDefault(r => string.Equals(r.Name, prevSelectedName, StringComparison.OrdinalIgnoreCase)) ?? RosterCharacters.FirstOrDefault()
            : RosterCharacters.FirstOrDefault();

        SelectedBattlePlayer = !string.IsNullOrWhiteSpace(prevPlayerName)
            ? RosterCharacters.FirstOrDefault(r => string.Equals(r.Name, prevPlayerName, StringComparison.OrdinalIgnoreCase)) ?? RosterCharacters.ElementAtOrDefault(0)
            : RosterCharacters.ElementAtOrDefault(0);

        SelectedBattleOpponent = !string.IsNullOrWhiteSpace(prevOpponentName)
            ? RosterCharacters.FirstOrDefault(r => string.Equals(r.Name, prevOpponentName, StringComparison.OrdinalIgnoreCase)) ?? RosterCharacters.ElementAtOrDefault(1)
            : RosterCharacters.ElementAtOrDefault(1);

        RefreshBattleHud();
        QuickDuelCommand.RaiseCanExecuteChanged();
        HealSelectedCharacterCommand.RaiseCanExecuteChanged();
        EquipDefaultItemCommand.RaiseCanExecuteChanged();
    }

    private void RefreshBattleHud()
    {
        var (p, e) = _session.Game.GetActiveBattleFighters();
        if (p != null && e != null && _session.Game.CurrentConfig?.IsTurnBasedActive == true)
        {
            HasActiveBattlePreview = true;
            CurrentBattleTurnNumber = _session.Game.Turns.Count;
            PlayerBattleName = p.Name;
            OpponentBattleName = e.Name;
            PlayerBattleHpText = $"{p.Health:F0} / {p.MaxHealth:F0} HP (SPD {p.Speed:F0})";
            OpponentBattleHpText = $"{e.Health:F0} / {e.MaxHealth:F0} HP (SPD {e.Speed:F0})";
            PlayerBattleHpPercent = p.MaxHealth > 0 ? Math.Clamp(p.Health / p.MaxHealth * 100.0, 0, 100) : 0;
            OpponentBattleHpPercent = e.MaxHealth > 0 ? Math.Clamp(e.Health / e.MaxHealth * 100.0, 0, 100) : 0;
            PlayerBattlePortrait = _imageLoader.ResolvePortrait(p.Name, p.LocalGraphicPath, _session.PortraitCache).Image;
            OpponentBattlePortrait = _imageLoader.ResolvePortrait(e.Name, e.LocalGraphicPath, _session.PortraitCache).Image;
            ActiveBattleSummary = $"Раунд {Math.Max(1, CurrentBattleTurnNumber)}: {p.Name} ({p.Health:F0} HP) vs {e.Name} ({e.Health:F0} HP)";
        }
        else
        {
            HasActiveBattlePreview = false;
            CurrentBattleTurnNumber = 0;
            PlayerBattleName = "-";
            OpponentBattleName = "-";
            PlayerBattleHpText = "Оберіть бійців або запустіть 'play'";
            OpponentBattleHpText = string.Empty;
            PlayerBattleHpPercent = 0;
            OpponentBattleHpPercent = 0;
            PlayerBattlePortrait = null;
            OpponentBattlePortrait = null;
            ActiveBattleSummary = $"Активного бою немає · Персонажів у грі: {_session.Game.Characters.Count}";
        }
    }

    private void RefreshCatalogImportFlags()
    {
        foreach (var card in _allCatalogCards)
        {
            card.IsImportedToGame = _session.Game.Characters.Any(c =>
                string.Equals(c.Name, card.Name, StringComparison.OrdinalIgnoreCase));
        }
    }

    public void RefreshStorageAndDocument()
    {
        var mdVisitor = new MarkdownExportVisitor();
        _session.Document.Root.Accept(mdVisitor);
        DocumentPreviewText = mdVisitor.GetMarkdown();

        var statsVisitor = new TextStatisticsVisitor();
        _session.Document.Root.Accept(statsVisitor);
        DocumentStatsText = $"Заголовків: {statsVisitor.HeadingsCount} · Абзаців: {statsVisitor.ParagraphsCount} · Слів: {statsVisitor.TotalWords}";

        CachedPortraitEntries.Clear();
        foreach (var entry in _session.PortraitCache.ListCachedPortraits())
            CachedPortraitEntries.Add(entry);

        var pStats = _session.PortraitCache.GetStats();
        var catalogJsonCount = _session.CatalogProvider is CachedCatalogProvider cc ? cc.GetCachedJsonCount() : 0;
        var repoExists = File.Exists(_session.RepoManager.FilePath);
        var repoBytes = repoExists ? new FileInfo(_session.RepoManager.FilePath).Length : 0;

        StorageInfoSummary =
            $"Директорія даних: {_session.StoragePaths.BaseDirectory}\n" +
            $"Файл сейвів: {_session.RepoManager.FilePath} ({(repoExists ? $"{repoBytes} байт" : "ще не створено")})\n" +
            $"Закешовано JSON каталогу: {catalogJsonCount}\n" +
            $"Закешовано портретів: {pStats.CachedFilesCount} файлів ({pStats.TotalSizeBytes} байт) · Cache hits: {pStats.CacheHits}, HTTP завантажень: {pStats.ServerDownloads}";
    }

    private void ApplyCatalogFilter()
    {
        var query = CatalogSearchQuery?.Trim() ?? string.Empty;
        var element = SelectedElementFilter ?? "Усі";

        FilteredCatalogCards.Clear();
        foreach (var card in _allCatalogCards)
        {
            if (!string.Equals(element, "Усі", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(card.Element, element, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!string.IsNullOrWhiteSpace(query) &&
                !card.Name.Contains(query, StringComparison.OrdinalIgnoreCase) &&
                !card.Title.Contains(query, StringComparison.OrdinalIgnoreCase) &&
                !card.Nation.Contains(query, StringComparison.OrdinalIgnoreCase) &&
                !card.WeaponType.Contains(query, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            FilteredCatalogCards.Add(card);
        }

        if (SelectedCatalogCard != null && !FilteredCatalogCards.Contains(SelectedCatalogCard))
        {
            SelectedCatalogCard = FilteredCatalogCards.FirstOrDefault();
        }
    }

    private void RaiseCatalogActionCanExecute()
    {
        RefreshCatalogCommand.RaiseCanExecuteChanged();
        CacheAllPortraitsCommand.RaiseCanExecuteChanged();
        CacheSelectedPortraitCommand.RaiseCanExecuteChanged();
        PickLocalPortraitFileCommand.RaiseCanExecuteChanged();
        ClearSelectedPortraitCacheCommand.RaiseCanExecuteChanged();
        ImportCatalogCharacterCommand.RaiseCanExecuteChanged();
    }

    private void RaiseGameCommandsCanExecute()
    {
        StartInteractivePlayCommand.RaiseCanExecuteChanged();
        ContinueBattleCommand.RaiseCanExecuteChanged();
        QuickDuelCommand.RaiseCanExecuteChanged();
        RunQuickCommand.RaiseCanExecuteChanged();
        CreateCustomCharacterCommand.RaiseCanExecuteChanged();
        HealSelectedCharacterCommand.RaiseCanExecuteChanged();
        EquipDefaultItemCommand.RaiseCanExecuteChanged();
        AutoSaveCommand.RaiseCanExecuteChanged();
    }

    private void RaiseSaveCommandsCanExecute()
    {
        SaveGameCommand.RaiseCanExecuteChanged();
        LoadSelectedSaveCommand.RaiseCanExecuteChanged();
        LoadLastSaveCommand.RaiseCanExecuteChanged();
        LoadSaveBySlotCommand.RaiseCanExecuteChanged();
        ContinueFromSelectedSaveCommand.RaiseCanExecuteChanged();
        DeleteSelectedSaveCommand.RaiseCanExecuteChanged();
    }

    public void Shutdown()
    {
        _inputChannel.CancelPending();
        _session.AutoSaveIfDirty();
    }

    public void Dispose()
    {
        _inputChannel.Dispose();
        _commandGate.Dispose();
    }
}
