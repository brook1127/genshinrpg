# Дизайн-документ проєкту (Software Design Document)


---

## 1. Вступ

### 1.1. Мета документа
Цей дизайн-документ описує архітектуру, математику бойової системи, моделі даних, користувацькі інтерфейси та порядок розгортання додатку Genshin RPG. Документ підготовлено як фінальну технічну специфікацію проєкту.

### 1.2. Масштаб проєкту
Додаток реалізовано на платформі .NET 10 (C#) у вигляді єдиного рішення `prac18-Булаєнко.slnx`, що поєднує дві наскрізні теми курсу:
1. Каталог персонажів на базі REST API `https://genshin.jmp.blue/` із JSON-парсингом, локальною буферизацією відповідей та зображень і вбудованим офлайн-резервом.
2. Покрокову текстову RPG-гру з розрахунком шкоди різних типів, чергою ходів за швидкістю, системою ефектів, інтерактивним діалогом створення героїв та збереженням стану гри.

Обидві теми працюють поверх спільного ядра (`Core` + `Infra`) і доступні через консольний інтерфейс (CLI) та віконний графічний інтерфейс (WPF GUI).

### 1.3. Терміни та скорочення
- API - зовнішній програмний інтерфейс для отримання карток персонажів у форматі JSON (`https://genshin.jmp.blue/`).
- CLI - командний інтерфейс користувача (`App.exe`).
- WPF / MVVM - графічна підсистема Windows Presentation Foundation та шаблон Model-View-ViewModel (`GenshinGui.exe`).
- AP (Action Points) - очки дій, що визначають порядок та частоту ходів у покроковому бою.
- Memento / Strategy / Command / Mediator / Observer / Visitor - застосовані патерни об'єктно-орієнтованого проєктування.

---

## 2. Загальний огляд системи

### 2.1. Основні можливості
Проєкт виконує повний цикл роботи з даними каталогу та грою:
- Завантаження списку та карток персонажів з Genshin API або вбудованих JSON-зразків (`SampleData/*.json`).
- Локальне кешування JSON-відповідей у `cache/catalog` та портретів у `cache/portraits` з індексом `portraits_index.json` для зменшення повторних запитів до сервера.
- Примусове оновлення списку каталогу командою `catalog --refresh` (`catalog-refresh`) або кнопкою "Оновити каталог" у GUI.
- Перегляд детальної інформації про персонажів разом із посиланням на графіку (`URL графіки` та локальний шлях у кеші).
- Створення власних персонажів через інтерактивний діалог (`create`), параметри командного рядка або форму у WPF.
- Імпорт персонажів із каталогу безпосередньо в ігровий ростер (`import-char` або кнопка "У гру +").
- Проведення покрокових боїв (`play`, `start-battle`, `next-turn`, `act`, `duel`) з переглядом історії кроків (`history`), швидким збереженням і паузою (`9` у меню бою).
- Збереження та відновлення стану гри, створених персонажів і текстового документа (`save`, `load`, `continue`, автозбереження в `AutoSave` і `LastSave`).

### 2.2. Середовище виконання
- Операційна система: Windows 10 або Windows 11 (x64).
- Платформа: .NET 10 (`net10.0` для `Project` та `net10.0-windows` для `Gui`).
- Зберігання користувацьких даних і кешу: `%LocalAppData%\GenshinApp` або шлях, переданий через аргумент `--data-dir <шлях>`.

---

## 3. Архітектура системи

### 3.1. Модульна декомпозиція (EXE + DLL)
Рішення поділене на чотири окремі проєкти/підсистеми:

1. `Project` (`App.exe` + `App.dll`, `net10.0`) - об'єднує ядро бізнес-логіки (`Core`), інфраструктурний шар (`Infra`) та консольну оболонку (`CLI`). `App.dll` також підключається як бібліотека залежностей до графічного клієнта.
2. `Gui` (`GenshinGui.exe` + `GenshinGui.dll`, `net10.0-windows`) - презентаційний шар WPF на базі MVVM. Містить вікно `MainWindow`, ViewModel-класи, адаптери потоку виводу й вводу (`GuiDisplayer`, `GuiInputChannel`), завантажувач зображень `WpfPortraitImageLoader` та вбудовані ресурси (`Assets/app.ico`, `Assets/Portraits/*.png`).
3. `Installer` (`SetupProgram.cs`, `InstallerCommon.cs`) - майстер встановлення `Setup.exe` і деінсталятор `Uninstall.exe`, скомпільовані під системний .NET Framework 4.x для запуску без зовнішніх залежностей.
4. `Tests` (`Tests.csproj`) - набір модульних та інтеграційних тестів на `xUnit` і `Moq`.

### 3.2. Взаємодія шарів та патерни проєктування

```mermaid
flowchart TB
    GUI["Gui (WPF / MVVM): MainWindow, MainViewModel, GuiDisplayer, GuiInputChannel"]
    CLI["Project/CLI: CLI Facade, ArgParser, ICommandStrategy, Renderers"]
    SESSION["Project/Infra/Session: RpgAppSession"]
    CORE["Project/Core: Game, Character, DamageCalculator, Turn, TextDocument, CatalogModels"]
    INFRA["Project/Infra: JsonRepositoryManager, CachedCatalogProvider, GenshinHttpCatalogProvider, LocalPortraitCacheService"]

    GUI --> SESSION
    CLI --> CORE
    SESSION --> CLI
    SESSION --> CORE
    SESSION --> INFRA
    CORE --> INFRA
```

У ядрі та оболонках використано такі патерни:
- Facade (`CLI`, `RpgAppSession`) - єдина точка запуску команд і керування сесією для консолі й GUI.
- Strategy (`ICommandStrategy` у CLI; `IAttackStrategy`: `StandardAttackStrategy`, `CriticalAttackStrategy`, `MagicAttackStrategy`, `ArmorPiercingAttackStrategy` у бою).
- Command (`CommandHandler`, `ICommand`, `RelayCommand` у WPF).
- Mediator (`IGameMediator` у `Game`) - централізує атаки й широкомовні повідомлення між персонажами.
- Memento (`CharacterMemento`, `CharacterCaretaker`) - знімок стану бійців перед боєм із можливістю відкоту після поразки.
- Observer (`ICharacterObserver`, `DisplayerCharacterObserver`) - сповіщення консолі та UI про зміну HP, отриману шкоду, смерть, нові предмети та здібності.
- Visitor (`ITextVisitor`, `MarkdownExportVisitor`, `TextStatisticsVisitor`) - обхід дерева `TextDocument` для експорту в Markdown і підрахунку статистики.

### 3.3. Обґрунтування архітектурних рішень
- Відокремлення `IDisplayer` та каналу вводу (`Func<string>` / `GuiInputChannel`) дозволило підключити один і той самий покроковий цикл гри `GameCommandStrategy` і до звичайної консолі, і до вікна WPF без дублювання ігрової логіки.
- Винесення збережень у `%LocalAppData%\GenshinApp` через `AppStoragePaths` гарантує, що програма не потребує прав адміністратора на запис у папку встановлення та зберігає сейви після оновлення файлів додатку.

---

## 4. Математика бойової системи та механіки гри

Цей розділ описує точні формули, реалізовані в `DamageCalculator`, `Character`, `Turn`, `StatusEffect` та `GenshinCharacterJsonParser`.

### 4.1. Параметри персонажа (`Character` та `CharacterProfile`)
Кожен боєць має базові та обчислювані характеристики:
- Здоров'я (`Health`, `MaxHealth`) - при додаванні предмета (`AddItem`) обидва показники збільшуються на `HpMod` (для `MaxHealth` враховується `max(0, HpMod)`).
- Сила атаки (`Power`) - базова сила плюс сума `PowerMod` від екіпірованих предметів.
- Ефективна броня (`Armor`):
  `Armor = max(0, BaseArmor + TotalArmorBonus + sum(ActiveEffects.ArmorMod) + DefenseArmorBonus)`
  де `DefenseArmorBonus = 5.0`, якщо персонаж перебуває у захисній стійці (`IsDefending == true`), інакше `0`.
- Ефективний опір (`EffectiveResistance`), обмежений інтервалом `[0; 0.95]`:
  `EffectiveResistance = clamp(Resistance + TotalResistanceBonus + sum(ActiveEffects.ResistanceMod) + DefenseResistBonus, 0.0, 0.95)`
  де `DefenseResistBonus = 0.25`, якщо `IsDefending == true`, інакше `0`.
- Швидкість (`Speed`), обмежена знизу значенням `10.0`:
  `Speed = max(10.0, BaseSpeed + TotalSpeedBonus + sum(ActiveEffects.SpeedMod))`

### 4.2. Загальні модифікатори атаки (`DamageCalculator.GatherModifiers`)
Перед обчисленням фінальної шкоди збираються бонуси атакуючого від предметів (`Profile`), обраної здібності (`Ability`) та активних статус-ефектів:
- Плоский бонус шкоди:
  `bonusFlat = TotalFlatDamageBonus + (ability.FlatBonus) + sum(Buff.FlatDamageBonus)`
- Базова майстерність:
  `bonusProf = 1.0 + TotalProficiencyBonus + (ability.ProficiencyBonus) + sum(Buff.ProficiencyBonus)`
- Послаблення від дебафів:
  `debility = sum(Debuff.DamageDebility)`
- Фінальний коефіцієнт майстерності:
  `profFactor = max(0.0, bonusProf - debility)`
- Сумарне пробиття опору:
  `resPen = TotalResistancePenetration + (ability.ResistancePenetration) + extraResistancePenetration`
- Коефіцієнт проходження крізь опір цілі (`resTgt = clamp(target.EffectiveResistance, 0.0, 1.0)`):
  `resFactor = max(0.0, 1.0 - resTgt + resPen)`

### 4.3. Формули шкоди за типами (`DamageType`)
1. Фізична шкода (`DamageCalculator.CalculatePhysical`):
   - `baseDmg = (ability.Power або attacker.Power) * strategyMultiplier`
   - `afterArmor = max(0.0, baseDmg - target.Armor)`
   - Якщо `afterArmor <= 0.0`, удар вважається повністю заблокованим бронею (`FinalDamage = 0.0`, `WasBlockedByArmor = true`).
   - Інакше:
     `FinalDamage = max(0.0, (afterArmor * resFactor + bonusFlat) * profFactor)`

2. Магічна шкода (`DamageCalculator.CalculateMagic`):
   - Повністю ігнорує броню цілі (`TargetArmor = 0`), але враховує опір, пробиття опору, плоскі бонуси та майстерність:
   - `dmgFlat = (ability.Power або attacker.Power) * strategyMultiplier`
   - `FinalDamage = max(0.0, (dmgFlat * resFactor + bonusFlat) * profFactor)`

3. Чиста / бронебійна шкода (`DamageCalculator.CalculateTrue`):
   - Ігнорує і броню, і опір (`armor = 0`, `resFactor = 1.0`):
   - `baseDmg = (ability.Power або attacker.Power) * strategyMultiplier`
   - `FinalDamage = max(0.0, (baseDmg + bonusFlat) * profFactor)`

### 4.4. Стратегії атаки (`IAttackStrategy`)
- `StandardAttackStrategy` - фізична атака з множником `strategyMultiplier = 1.0`.
- `CriticalAttackStrategy` - фізична атака з множником `Multiplier` (за замовчуванням `2.0`, у стартового героя Лучник Лордран `1.8`).
- `MagicAttackStrategy` - магічна атака з додатковим пробиттям опору `extraResistancePenetration = ResistancePenetration` (наприклад, `0.10` у Жерця Форайса).
- `ArmorPiercingAttackStrategy` - чиста атака (`CalculateTrue`), що обходить броню та опір.

### 4.5. Покроковий бій, черга швидкості та статус-ефекти (`Turn`)
Кожен раунд бою в `Turn.BeginTurn()` виконується за детермінованим алгоритмом:
1. Скидається захисна стійка (`IsDefending = false`) для кожного живого учасника, після чого викликається `TickEffects()`:
   - Якщо ефект має `DamagePerTurn > 0`, наноситься періодична шкода (доки боєць живий).
   - Якщо ефект має `HealPerTurn > 0`, відновлюється здоров'я (не вище `MaxHealth`).
   - Лічильник `RemainingTurns` зменшується на `1`; при досягненні `0` ефект видаляється зі списку активних.
2. Усім живим учасникам нараховуються очки дій: `ActionPoints += Speed`. Якщо жоден боєць ще не досяг порогу `100.0`, крок додавання повторюється до появи першого готового бійця.
3. Формується черга `ActionQueue` (обмеження безпеки до `32` дій за раунд): на кожній ітерації обирається учасник із `AP >= 100.0`, найбільшим поточним `AP` (при рівності меншою кількістю вже виданих ходів у цьому раунді, далі більшою `Speed`), додається в чергу, а його симульований `AP` зменшується на `100.0`. Завдяки цьому швидші герої (наприклад, зі швидкістю `200` проти `100`) ходять частіше, а залишок AP (`50` при швидкості `150`) переноситься на наступний раунд.
4. Під час фактичного виконання дії `Turn.Act(...)` з `ActionPoints` списується `100.0` (якщо `AP >= 100.0`), а в журнал `Turn.History` записується `TurnActionRecord` із номером кроку, дією, здібністю, шкодою/лікуванням, HP до й після та текстовою формулою `Breakdown`.

У покроковому циклі `play` гравець може обрати дії:
- `1` - базова атака за активною стратегією;
- `2` - здібність (підтримує індекс `2 <номер>`, завдає шкоди за `ability.DamageType`, може лікувати на `HealAmount` або накладати `Buff` на себе / `Debuff` на ціль);
- `3` - захист (`+5` броні та `+25%` опору до початку наступного ходу);
- `4` - лікування (`+30 HP`);
- `5` - втеча з бою;
- `6` - магічна атака (ігнорує броню);
- `7` - виведення історії кроків бою (`TurnHistoryRenderer`);
- `8` - швидке збереження стану під іменем `BattleSave-T{TurnNumber}`;
- `9` - пауза бою зі збереженням у `LastSave` для подальшого продовження командою `continue`.

У разі поразки спрацьовує механізм відновлення стану через `CharacterMemento` (`Save()` перед початком бою і `Restore()` за підтвердженням `y`).

### 4.6. Адаптація даних із Genshin API (`GenshinCharacterJsonParser`)
З відповіді API (останній рядок `ascension_materials` або резервні значення за рідкістю: 5 зірок -> `12000 / 300 / 720`, 4 зірки -> `10000 / 220 / 600`, Crit `0.05`) обчислюються бойові характеристики:
- `GameHp = round(max(80, BaseHP / 85.0), 1)`
- `GamePower = round(max(16, BaseATK / 9.5), 1)`
- `GameArmor = round(max(2, BaseDEF / 110.0), 1)`
- `GameResistance = round(clamp(0.05 + BaseDEF / 6000.0, 0.05, 0.35), 2)`
- `GameSpeed` за зброєю: `Bow` = `140`, `Sword` = `135`, `Polearm` = `130`, `Catalyst` = `115`, `Claymore` = `100`, інше = `110`.

---

## 5. Проєктування даних та постійність

### 5.1. Сховище `repository.json`
У `JsonRepositoryManager` реалізована поліморфна JSON-серіалізація (`[JsonDerivedType]` на базі `SaveBase`):
- `Repository`: `LastModified`, `LastSaveName`, словник `Saves` з колекціями `"Characters"`, `"GameStates"`, `"Documents"`.
- `CharacterSave`: знімок персонажів (`CharacterData`), їхніх здібностей (`AbilityData`) і предметів (`ItemData`), включно зі стратегією (`StrategyName`, `StrategyParam`), активними ефектами, `ActionPoints`, `IsDefending` і `LocalGraphicPath`.
- `GameStateSave`: повний стан сесії бою (`PlayerName`, `OpponentName`, `ParticipantNames`, `CurrentTurnNumber`, `IsTurnBasedActive`, ростер і список `TurnData` з `TurnActionRecordData` та `ActionQueueNames`).
- `TextSave`: дерево розділів та абзаців документа (`HeadingData`, `ParagraphData`).

Повторне збереження під існуючою назвою оновлює відповідний слот без дублювання. При запуску `RpgAppSession` автоматично завантажує `LastSaveName` (або створює 6 стартових персонажів у порожній сесії). Після дій, що змінюють стан, і при закритті програми спрацьовує автозбереження в `AutoSave`.

### 5.2. Двоетапна буферизація каталогу та портретів
1. `CachedCatalogProvider` кешує список ID (`characters_list.json`) і JSON-опис кожного героя (`{id}.json`) у `cache/catalog`. При помилці чи недоступності сервера `GenshinHttpCatalogProvider` перемикається на вбудований `StubGenshinCatalogProvider` (5 персонажів у `Project/Infra/Api/SampleData/`).
2. `LocalPortraitCacheService` перед HTTP-запитом перевіряє `portraits_index.json` і наявність непорожнього файлу в `cache/portraits`. Якщо файл уже збережено (і не передано `forceRefresh`), повертається локальний шлях із нулем мережевих запитів. У разі HTTP-помилки чи HTML-заглушки замість зображення файл не записується в кеш.

---

## 6. Користувацькі інтерфейси

### 6.1. Командний інтерфейс (`CLI`)
Підтримує запуск із параметрами командного рядка та інтерактивний цикл (`>`). Основні групи команд:
- Каталог та кеш: `catalog` (`--refresh`), `catalog-refresh`, `catalog-show <id>`, `catalog-portrait <id|all> [--refresh]`, `cache-info`, `cache-clear [id] [--all]`.
- Керування персонажами: `list`, `show <id|ім'я>`, `status <id|ім'я>`, `create` (діалог або флаги `--name`, `--hp`, `--power`, `--armor`, `--speed`, `--resist`, `--graphic`, `--ability`, `--item`), `import-char <id | --file path>`, `set-strategy`, `equip`, `learn`, `heal`.
- Гра та історія: `play`, `continue [сейв]`, `start-battle <p1> <p2>`, `next-turn`, `act`, `history`, `attack`, `duel`.
- Сейви та документ: `save [назва]`, `load [назва]`, `saves`, `delete-save <назва>`, `doc-show`, `stats`, `export [файл.md]`.

### 6.2. Графічний інтерфейс (`WPF`)
Головне вікно `MainWindow` побудоване за патерном MVVM і містить верхню панель статусу (індикатор бою, останній сейв, кнопка швидкого збереження) та три вкладки:
1. "Каталог персонажів" - пошук, фільтр за елементом, кнопки "Оновити каталог" і "Кешувати всі портрети", прокручуваний список композитних карток (`PortraitImage`, рідкість, ім'я, титул, елемент, зброя, регіон, фракція, RPG-стати, кнопки "Деталі" й "У гру +") та панель інспектора з талантами і діями кешу.
2. "Текстова гра (Консоль і Сейви)" - HUD поточного бою (портрети, HP-прогрес, раунд), панель швидких команд (`play`, `continue`, вибір бійців для дуелі, `list`, `history`, `help`), поле консольного виводу `ConsoleOutputBox` на базі `GuiDisplayer`, рядок вводу і кнопки циклічних відповідей (`1-9`, `y/n` через `GuiInputChannel`), а також права панель керування збереженнями.
3. "Персонажі гри, Журнал і Кеш" - ростер, форма створення персонажа, редактор/експортер `TextDocument` і статистика локального кешу.

Для відображення портретів `WpfPortraitImageLoader` спершу читає файл із локального кешу через `MemoryStream` (`BitmapCacheOption.OnLoad`, без блокування файлу на диску), а за його відсутності підставляє вбудовані ресурси з `Assets/Portraits/`.

---

## 7. Розгортання, збірка та залежності

### 7.1. Конфігурації збірки
У файлі `Directory.Build.props` зафіксована версія `1.0.0` і розділено профілі компіляції:
- `Debug`: `Optimize=false`, `DebugSymbols=true`, `DebugType=portable` (для налагодження).
- `Release`: `Optimize=true`, `TieredCompilation=true`, для `Project` та `Gui` встановлено `DebugSymbols=false` і `DebugType=none` (оптимізація та видалення `.pdb`).

### 7.2. Пакети постачання
Скрипт `scripts/build-release.ps1` (запуск через `build.bat`) формує в папці `dist/` такі збірки:
1. `GenshinApp-v1.0.0-win-x64-Setup.exe` - автономний Windows-інсталятор (на базі вбудованого у Windows .NET Framework 4.x), що розгортає додаток у `%LocalAppData%\Programs\GenshinApp`, створює ярлики, веде `install_manifest.txt`, додає `Uninstall.exe` та реєструє програму в `HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\GenshinApp`. Підтримує тихий режим `/S`.
2. `GenshinApp-v1.0.0-win-x64-Portable.zip` - портативна автономна збірка (`win-x64` із вбудованим .NET 10 runtime).
3. `GenshinApp-v1.0.0-win-x64-Standalone\GenshinGui.exe` - єдиний виконуваний файл GUI (`PublishSingleFile=true`, `IncludeNativeLibrariesForSelfExtract=true`).
4. `GenshinApp-v1.0.0-win-x64-FrameworkDependent\` - модульна збірка без runtime (8 файлів: `GenshinGui.exe`, `GenshinGui.dll`, `App.exe`, `App.dll`, `*.deps.json`, `*.runtimeconfig.json`).

### 7.3. Передумови та залежності
- Користувачу для `Setup.exe`, `Portable.zip` та `Standalone` достатньо 64-розрядної Windows 10/11 (встановлювати `.NET 10` окремо не потрібно). Для `FrameworkDependent` потрібен встановлений .NET 10 Desktop Runtime (x64).
- Розробнику для збірки потрібні .NET 10 SDK (`10.0.x`) на Windows x64, системний компілятор `csc.exe` (.NET Framework 4.x) для пакування інсталятора та відновлення NuGet-пакетів (`xUnit`, `Moq`, `Microsoft.NET.Test.Sdk`, `coverlet.collector`), які потрібні виключно для тестів.

---

## 8. Тестування та верифікація

Набір тестів у `Tests/` охоплює:
- бойову математику (`DamageCalculatorTests`), покрокову чергу AP і статус-ефекти (`TurnBasedCombatTests`), базові сценарії (`GameTests`, `CharacterTests`);
- патерни Command, Memento, Mediator, Observer, Strategy, Visitor (`Tests/Patterns/`);
- парсер аргументів, локалізацію чисел, інтерактивний діалог, оновлення каталогу, команди та збереження сесії (`Tests/CLI/`);
- парсинг JSON Genshin API, кешування портретів та репозиторій (`GenshinCatalogTests`, `PortraitCacheServiceTests`, `JsonRepositoryManagerTests`);
- інтеграцію WPF ViewModel та ресурсів (`Practical16GuiTests`, `ReleaseDeploymentTests`).

Команда перевірки: `dotnet test prac18-Булаєнко.slnx -c Release`.
