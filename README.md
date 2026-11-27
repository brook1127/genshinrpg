# Genshin RPG - Каталог персонажів та текстова гра


Проєкт об'єднує каталог персонажів (API `https://genshin.jmp.blue/` + вбудовані офлайн-зразки, кешування JSON і портретів) та покрокову текстову RPG-гру з консольним (`CLI`) і віконним графічним (`WPF`) інтерфейсами поверх спільного ядра.

---

## 1. Структура рішення (`prac18-Булаєнко.slnx`)

- `Project/` (`App.exe` + `App.dll`, `net10.0`) - ядро бізнес-логіки (`Core`), інфраструктура збереження та кешу (`Infra`), консольний інтерфейс (`CLI`).
- `Gui/` (`GenshinGui.exe` + `GenshinGui.dll`, `net10.0-windows`) - віконний інтерфейс WPF за патерном MVVM із вбудованими ресурсами (`Assets/app.ico`, `Assets/Portraits/*.png`).
- `Installer/` (`SetupProgram.cs`, `InstallerCommon.cs`) - майстер встановлення Windows (`Setup.exe`) та деінсталятор (`Uninstall.exe`).
- `Tests/` (`Tests.csproj`) - модульні та інтеграційні тести на `xUnit` і `Moq`.
- `scripts/build-release.ps1` та `build.bat` - автоматична збірка `Release`-пакетів у папку `dist/`.
- `design.md` - повний дизайн-документ проєкту (включно з математикою бою, механіками, архітектурою, даними та розгортанням).

---

## 2. Основні можливості

- **Каталог персонажів**: перегляд і примусове оновлення списку (`catalog`, `catalog --refresh`, `catalog-refresh`, кнопка "Оновити каталог"), картки з детальним описом і посиланням на графіку (`catalog-show <id>`), локальна буферизація портретів (`catalog-portrait <id|all> [--refresh]`), композитні картки з фільтром і пошуком у WPF, імпорт у гру (`import-char` / кнопка "У гру +").
- **Текстова гра**: інтерактивне створення героя (`create` через діалог або з прапорцями, форма у WPF), налаштування стратегій атаки (`standard`, `critical`, `piercing`, `magic`), предметів і здібностей, покроковий бій (`play`, `start-battle`, `next-turn`, `act`, `duel`), черга дій за швидкістю (`ActionPoints`), статус-ефекти, історія кроків (`history`), збереження та продовження з останнього сейву (`save`, `load`, `continue`, `AutoSave`, `LastSave`).

---

## 3. Залежності та передумови

### Для кінцевого користувача
- **ОС**: Windows 10 або Windows 11 (x64).
- **Середовище виконання**:
  - Пакети `Setup.exe`, `Portable.zip` та `Standalone\GenshinGui.exe` містять вбудоване середовище **.NET 10 (`win-x64`)** (окремо встановлювати нічого не потрібно). Майстер `Setup.exe` використовує системний .NET Framework 4.x, присутній у Windows за замовчуванням.
  - Модульна збірка `FrameworkDependent` (без рантайму) потребує встановленого **.NET 10 Desktop Runtime (x64)**.
- **Офлайн-робота**: за відсутності інтернету або недоступності `https://genshin.jmp.blue/` додаток автоматично використовує вбудовані JSON-дані (`SampleData/*.json`) та вбудовані офлайн-портрети.
- **Шлях даних**: сейви (`repository.json`) та кеш (`cache/catalog`, `cache/portraits`) зберігаються у `%LocalAppData%\GenshinApp` або в папці, заданій через `--data-dir <шлях>`.

### Для розробника (збірка з коду)
- **.NET 10 SDK (`10.0.x`)** на Windows x64.
- **Системний компілятор `csc.exe`** (`C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`) для компіляції `Uninstall.exe` і `Setup.exe`.
- **NuGet-пакети (тільки для `Tests`)**: `Microsoft.NET.Test.Sdk` (`17.14.1`), `xunit` (`2.9.3`), `xunit.runner.visualstudio` (`3.1.4`), `Moq` (`4.20.72`), `coverlet.collector` (`6.0.4`). Основні проєкти `Project` і `Gui` зовнішніх NuGet-пакетів не мають.

---

## 4. Команди запуску, тестування та збірки

```powershell
# запуск усіх тестів у Release
dotnet test prac18-Булаєнко.slnx -c Release

# запуск графічного інтерфейсу (WPF)
dotnet run --project Gui/Gui.csproj -c Release

# запуск консольного інтерфейсу (CLI)
dotnet run --project Project/Project.csproj -c Release
dotnet run --project Project/Project.csproj -c Release -- list
dotnet run --project Project/Project.csproj -c Release -- catalog --refresh
dotnet run --project Project/Project.csproj -c Release -- duel "Жрець Форайс" "Печерний Троль"

# повна збірка всіх Release-дистрибутивів у папку dist/
.\build.bat
```

Для `dist/` збираються:
1. `GenshinApp-v1.0.0-win-x64-Setup.exe` - автономний Windows-інсталятор (підтримує також `/S --dir="C:\Path"`).
2. `GenshinApp-v1.0.0-win-x64-Portable.zip` - портативна автономна збірка.
3. `GenshinApp-v1.0.0-win-x64-Standalone\GenshinGui.exe` - єдиний автономний виконуваний файл GUI.
4. `GenshinApp-v1.0.0-win-x64-FrameworkDependent\` - модульна збірка (`GenshinGui.exe`, `GenshinGui.dll`, `App.exe`, `App.dll`, `*.deps.json`, `*.runtimeconfig.json`).
5. `CHECKSUMS.sha256` - контрольні суми SHA-256.
