# CrossApp

Наскрізний проєкт з крос-платформного програмування. Студентка: Шаповал Анна, група ФЕІ-34.

## Предметна область

**Назва:** Бібліотека.
**Сутності:** `Book` (видання), `BookCopy` (примірник), `Reader` (читач), `Loan` (видача).
**Призначення:** ведення обліку видачі примірників книг читачам та контроль повернень.

## Структура solution

```
CrossApp/
├── CrossApp.sln
├── README.md
├── .gitignore
└── src/
    ├── Core/
    │   ├── Core.csproj              (TargetFrameworks: net8.0;net10.0)
    │   ├── EnvironmentInfo.cs       (EnvironmentReport + EnvironmentInfo, namespace Core)
    │   └── Dto/
    │       └── EnvironmentReportDto.cs  (DTO для JSON-виводу, namespace Core.Dto)
    └── Cli/
        ├── Cli.csproj               (ProjectReference на Core; TargetFrameworks: net8.0;net10.0)
        └── Program.cs               (лише виклик Core і форматування виводу)
```

Core — class library, не має точки входу й не запускається самостійно.
Залежність одностороння: **Cli → Core**. Core не посилається на Cli (це
спричинило б циклічну залежність), тому його без змін можна буде підключити
до майбутніх проєктів Api (тиждень 10) та Blazor-клієнта (тиждень 12).

### Домовленість про каталоги в Core на весь семестр

| Каталог | Що там буде | Коли |
|---|---|---|
| `Core/Dto/` | record-типи формату даних: BookDto, ReaderDto, LoanDto | тиждень 3 |
| `Core/Domain/` | сутності з поведінкою та інваріантами: Book, BookCopy, Reader, Loan | тиждень 4 |
| `Core/Storage/` | реалізації сховищ | тиждень 5 |

Правило: у `Program.cs` немає бізнес-логіки. Якщо рядок можна повторно
використати в Api або Blazor, він належить Core. Цього тижня Core ще не
містить доменної логіки — лише допоміжний код для отримання інформації
про середовище виконання.

## Перевірка структури (самоперевірка)

```
dotnet --list-sdks
dotnet --info
dotnet sln list
type src\Cli\Cli.csproj
dotnet build src/Core/Core.csproj
dir src\Core\bin\Debug
```

`dotnet --list-sdks` показує встановлені SDK, `dotnet --info` — RID машини.
`dotnet sln list` показує два проєкти (Cli і Core), `Cli.csproj` містить
ProjectReference на Core, Core збирається окремо, а в `bin\Debug`
є два підкаталоги — `net8.0` і `net10.0`.

## Запуск

Оскільки Cli має два TFM, для `dotnet run` потрібно вказати `-f`:

```
chcp 65001
dotnet build
dotnet run --project src/Cli -f net8.0
dotnet run --project src/Cli -f net10.0
dotnet run --project src/Cli -f net8.0 -- --json
```

## Формат вхідного файлу (data/sample.csv) lab3

Роздільник колонок — `;`; перший рядок — заголовок (`id;isbn;title;year`),
кодування — UTF-8. Биті рядки (замало колонок, порожній ISBN/назва,
некоректний рік) не перуривають імпорт — вони пропускаються й виводяться
окремим списком з номером рядка.
### Перевірка сценаріїв lab3

```powershell
# Коректні + пошкоджені рядки одночасно
dotnet run --project src/Cli -- data\sample.csv

# Неіснуючий файл
dotnet run --project src/Cli -- data\немає-такого-файлу.csv
echo $LASTEXITCODE
```
### Додаткове завдання (опційно)

- `BookJsonImporter` — другий імпортер на тих самих типах (`data/sample.json`).
  Вибір імпортера за розширенням файлу (`.csv` / `.json`) — у `Program.cs`.
- `MixedCsvImporter` розпізнає рядки за префіксом (`B;...` — книга,
  `R;...` — читач) в одному файлі `data/sample-mixed.csv`.
- Статистика імпорту (усього / прийнято / пропущено / % помилок) одним
  рядком у виводі Cli.
  
  ## Лабораторна робота 4 — доменна модель (BookCopy, Loan)

### Інваріанти

| Сутність / метод | Інваріант | Виняток при порушенні |
|---|---|---|
| `BookCopy.Create(id, isbn)` | `Id` та `Isbn` не можуть бути порожніми | `ArgumentException` |
| `BookCopy.Issue()` | не можна видати примірник, який вже видано | `InvalidOperationException` |
| `BookCopy.Return()` | не можна повернути примірник, який не видано | `InvalidOperationException` |
| `Loan.Open(...)` | примірник на момент видачі має бути вільним (делегує перевірку в `BookCopy.Issue()`) | `InvalidOperationException` |
| `Loan.Close(returnedOn, copy)` | дата повернення не може бути раніше дати видачі | `ArgumentException` |
| `Loan.Close(...)` → `EnsureTransition` | дозволений лише перехід статусу `Open → Closed`; `Closed → Closed` заборонено | `InvalidOperationException` |
| `LoanLimitPolicy.OpenWithLimit(...)` | в одного читача не може бути більше **5** активних (відкритих) видач одночасно | `InvalidOperationException` |

### Команди для запуску
```bash
# лаб. 4 (сценарій успіху + 4 порушення інваріантів)
dotnet run --project src/Cli -- data\sample.csv
# Те саме, але з JSON-файлом 
dotnet run --project src/Cli -- data\sample.json
# Змішаний файл (демонструє розпізнавання за префіксом книги/читача)
dotnet run --project src/Cli -- data\sample-mixed.csv

## Команди, якими додано Core і посилання

```bash
dotnet new classlib -n Core -o src/Core -f net8.0
dotnet sln add src/Core/Core.csproj
dotnet add src/Cli/Cli.csproj reference src/Core/Core.csproj
```

Перевірка: `src/Cli/Cli.csproj` містить
`<ProjectReference Include="..\Core\Core.csproj" />`.

## Публікація

Через multi-targeting у кожній команді publish вказано `-f net8.0`,
а `-o` задає каталог результату:

```bash
dotnet publish src/Cli -c Release -f net8.0 -r win-x64 --self-contained true  -o publish/self-contained
dotnet publish src/Cli -c Release -f net8.0 -r win-x64 --self-contained false -o publish/framework-dependent
dotnet publish src/Cli -c Release -f net8.0 -r linux-x64 --self-contained true -o publish/linux-x64
```

Додатково опубліковано:

```bash
dotnet publish src/Cli -c Release -f net8.0 -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish/single-file
dotnet publish src/Cli -c Release -f net8.0 -r win-x64 --self-contained true -p:PublishTrimmed=true -o publish/trimmed
dotnet publish src/Cli -c Release -f net8.0 -r win-x64 --self-contained true -p:PublishTrimmed=true -p:PublishSingleFile=true -o publish/trimmed-single-file
```

Запуск саме з каталогу publish (не через `dotnet run`):

```powershell
.\publish\self-contained\Cli.exe
.\publish\framework-dependent\Cli.exe
```

Розмір каталогу publish:

```powershell
(Get-ChildItem -Recurse <шлях publish> | Measure-Object Length -Sum).Sum/1MB
```

```bash
du -sh <шлях publish>
```
## Лабораторна 5: сервісний шар, два сховища, ручний DI

### Домен і контракт
Головна сутність — `BookCopy` (примірник книги). Контракт `IBookCopyStore` (`Core/Abstractions`) має 5 методів:
- `List()` повертає `IReadOnlyList`, щоб зовнішній код не міняв сховище в обхід `Add/Update/Remove`;
- `GetById(id)` повертає `BookCopy?`, бо запису може не бути;
- `Add(item)`, `Update(item)`, `Remove(id)`.

В інтерфейсі немає нічого «про файл» (`Save`, `Flush`): контракт містить лише операції, потрібні сервісу.
Бізнес-операції у `LendingService`: `AddBook`, `IssueCopy`, `ReturnCopy`. Інваріанти перевіряє сама сутність
(`BookCopy.Create/Issue/Return`), сховище лише гарантує унікальність id.

### Дві реалізації
| | InMemoryBookCopyStore | FileBookCopyStore |
|---|---|---|
| Де дані | `Dictionary` у пам'яті | кеш у пам'яті + JSON-файл |
| Шлях | — | `data/catalog.json` біля виконуваного файлу (`bin/Debug/net8.0/data/`) |
| Формат | — | JSON-масив `BookCopyDto` з відступами |
| Життя даних | зникають після виходу | зберігаються між запусками |
| Механіка | початкові дані з `SampleData` | дозавантаження при першому зверненні, запис на диск після кожної зміни (`Flush`) |

На диск іде DTO (`BookCopyDto`), а мапінг робить `BookCopy.ToDto()/FromDto()`: формат файлу не диктує форму домену.

### Схема залежностей
`Cli → LendingService → IBookCopyStore → InMemoryBookCopyStore | FileBookCopyStore`

### Запуск і вивід
```
dotnet run --project src/Cli            # Сховище: InMemoryBookCopyStore
dotnet run --project src/Cli -- --file  # Сховище: FileBookCopyStore
```
## Лабораторна 6: доменні події, делегати Action/Func, лямбди

### Що змінено
Сервіс `LendingService` тепер сам повідомляє про зміни стану подією, а що з цим робити, вирішує зовнішній код.
У `Core` немає ні `Console`, ні роботи з файлами логів.

| Файл | Що там |
|---|---|
| `Core/Events/LendingChangeKind.cs` | `enum`: `BookAdded`, `CopyIssued`, `CopyReturned` |
| `Core/Events/LendingChangedEventArgs.cs` | дані події: `CopyId`, `Kind`, `ReaderId`, `DueDate`, `At` |
| `Core/Services/LendingService.cs` | `event EventHandler<LendingChangedEventArgs>? Changed` і приватний `OnChanged` |
| `Cli/Program.cs` | підписка, відписка, лямбда-лічильник, лог у `logs/app.log` |

### Які зміни стану стали подіями
- `AddBook` → `BookAdded`;
- `IssueCopy` → `CopyIssued` (з `ReaderId` і `DueDate`);
- `ReturnCopy` → `CopyReturned`.

Подія піднімається лише після успішної зміни (`_store.Add/Update`). Якщо сутність кидає виняток через порушений
інваріант, повідомлення немає.

### Підписники
1. `OnLendingChanged` — локальний метод у `Program.cs`: друкує рядок у консоль і дописує його у `logs/app.log`.
   Це іменований метод, щоб можна було відписатися через `-=`.
2. Лямбда-лічильник `(_, _) => changes++` із замиканням над локальною змінною `changes`.

На тижні 10 підписником стане логер проєкту Api, на тижні 12 — компонент Blazor, який оновлює таблицю.
Змін у `Core` для цього не потрібно.

### Func замість події
`LendingService.Search(Func<BookCopy, bool> predicate)` використовується там, де треба отримати значення назад
(список), а подія призначена лише для сповіщення «щось сталося».

### Запуск
```
dotnet run --project src/Cli
```
Лог-файл створюється кодом через `Path.Combine(AppContext.BaseDirectory, "logs", "app.log")`
(`src/Cli/bin/Debug/net8.0/logs/app.log`).

Фрагмент виводу:
```
18:16:40 BookAdded    19549ae0
18:16:40 CopyIssued   19549ae0 видано читачу R-007 до 22.11.2026
Подій отримано: 2
  Помилка: Немає запису з id=NOPE.     (події немає, лічильник не змінився)
Подій отримано: 2
Подій отримано: 3                      (після -= консоль мовчить, +1 лише від лямбди)
```
У `logs/app.log` лише перші два рядки; операція після відписки в лог не потрапляє.

### Чому подія, а не прямий виклик логера
1. `Core` не залежить від консолі й файлової системи, тому його можна використати в Api і Blazor без змін.
2. Підписників можна додавати і прибирати, не змінюючи `Core`; тест може підписатися на подію і перевірити, що
   повідомлення сформовано, не читаючи консоль чи файл.

### Додаткові завдання
1. `INotificationSink` (`Core/Abstractions`) з реалізаціями `ConsoleSink` і `FileSink` (`Cli`); Cli передає канал
   сервісу через конструктор (ручний DI). Порівняння з подією: подія для багатьох незалежних слухачів,
   інтерфейс для одного явного каналу за контрактом.
2. `BookCsvImporter.Load(path, Action<string>? onSkipped)`: імпортер повідомляє викликача про кожен пропущений рядок.
3. `async`-обробник події це `async void`: виклик не може дочекатись завершення, а виняток після `await` не
   перехоплюється `try/catch` навколо `Invoke` і може завершити процес (детально на тижні 8).
   
### Без DI-контейнера
`Microsoft.Extensions.DependencyInjection` не підключено: залежності передаються вручну через конструктор у `Program.cs`.
Контейнер з'явиться на тижні 10 разом з Api.

## Лабораторна 7: звіти через LINQ

Звіти лежать у `Core/Reports/ReportService.cs`: вони приймають `IEnumerable<T>` і повертають `IReadOnlyList<DTO>`
(DTO описані в `Core/Reports/ReportDtos.cs`). `Cli` лише викликає звіти й друкує результат (`Cli/ReportCommands.cs`),
власних `Where`/`GroupBy` там немає. Без підкоманди `report-...` програма працює, як у лабораторних 3-6.

### Підкоманди

| Підкоманда | Що показує | Основні оператори |
|---|---|---|
| `report-top` | топ-5 читачів за кількістю видач | `GroupBy`, `Select`, `OrderByDescending`, `ThenBy`, `Take` |
| `report-overdue` | прострочені видачі (термін 14 днів) | `Where`, `OrderBy`, `ThenBy`, `Select` |
| `report-groups` | видання за десятиліттями | `GroupBy`, `Count`, `Sum` |
| `report-sum` | кількість видань, примірників, середнє, максимум | `Count`, `Sum`, `Average`, `Max` |
| `report-defer` | демонстрація відкладеного виконання | `Where`, `Count()`, `ToList()` |
| `report-join` | видачі з назвами видань | `Join` |
| `report-copies` | примірників на видання (включно з 0) | `GroupJoin` |
| `report-topbooks` | топ-3 видань за примірниками і за видачами | власний `TopBy` |
| `report-query` | той самий звіт про десятиліття в синтаксисі запитів | `from ... group ... into ... let ... orderby` |
| `report-bench` | час і пам'ять на 100 000 видач | `Stopwatch` |

Запуск: `dotnet run --project src/Cli -- report-top`.

### Стабільний порядок
Усі топи й сортування мають другий ключ (`ThenBy` за ідентифікатором або назвою), щоб за однакового значення першого
ключа порядок рядків не змінювався між запусками. Наприклад, у `report-top` читачі R-003 і R-004 мають по 3 видачі,
і їх розрізняє `ThenBy(ReaderId)`.

### Відкладене виконання (`report-defer`)
Запит `source.Where(c => !c.IsIssued)` лише описує фільтр і нічого не виконує. Він виконується щоразу, коли його
перебирають: під час першого `Count()` і під час другого. Між ними в `source` додано примірник, тому перший `Count()`
дав 18, а другий 19. `ToList()` виконує запит один раз і зберігає результат, тому знімок лишився 19 навіть після
`source.Clear()`, а сам запит після очищення дав 0. `Count` у списку це властивість із вже збереженим числом, а
`query.Count()` це метод, що проходить послідовність заново.

### Порожнє джерело
`Totals` перевіряє порожню послідовність до виклику `Average` і `Max` (вони на порожній послідовності кидають
`InvalidOperationException`, а `Sum` повертає 0). `PrintLines` для порожнього звіту друкує «(порожньо)».

### Додаткові завдання
1. **`Join` і `GroupJoin`.** `LoanLines` з'єднує видачі, примірники й видання (`report-join`). `CopiesPerBook`
   (`report-copies`) використовує `GroupJoin`, тому видання з 0 примірників лишаються у звіті, а `Join` їх би відкинув.
2. **Власний метод-розширення** `TopBy<T>(this IEnumerable<T>, Func<T,int>, int, Func<T,string>)` з обов'язковим
   другим ключем. Використано у двох звітах: `TopBooksByCopies` і `TopBooksByLoans` (`report-topbooks`).
3. **Синтаксис запитів.** `ByDecadeQuery` написано через `from ... group ... into ... let ... orderby ... select`
   (`report-query`). Результат збігається з методним `ByDecade` (перевірка `SequenceEqual` дає `True`). Запити зручніші,
   коли потрібні проміжна змінна (`let`) і кілька `orderby`; у простих ланцюжках `Where/Select/Take` методний синтаксис
   коротший.
4. **Stopwatch на 100 000 згенерованих видач** (`report-bench`, 20 запусків після прогріву, `seed = 42`):

   | Варіант | Час на запуск | Пам'ять на запуск |
   |---|---|---|
   | без проміжних `ToList` | 25,56 мс | 2 357 КБ |
   | `ToList` у кожному кроці | 23,96 мс | 3 153 КБ |

   Час практично однаковий (різниця в межах похибки вимірювання, бо основну роботу, `GroupBy` по 100 000 записів,
   виконують обидва варіанти). Зайві `ToList` збільшують використання пам'яті приблизно на 800 КБ: це копія списку зі
   100 000 посилань (100 000 × 8 байт). Висновок: проміжні `ToList` швидкості не додають, а лише витрачають пам'ять,
   тому матеріалізувати результат варто один раз, у кінці ланцюжка.
## Лабораторна 8: async/await, скасування, DomainException, unit-тести

### Що додано

| Файл | Призначення |
|---|---|
| `src/Core/DomainException.cs` | виняток для порушень бізнес-правил домену |
| `src/Core/Abstractions/ICatalogImporter.cs` | асинхронний контракт імпорту (`LoadAsync`, `LoadStreamAsync`) |
| `src/Core/Import/JsonCatalogImporter.cs` | асинхронне читання каталогу з JSON |
| `LendingService.ImportAsync` / `ImportStreamAsync` | додавання записів у сховище з подіями `Changed` |
| `src/Cli/ImportCommands.cs` | підкоманди `async-import`, `async-stream`, `async-generate` |
| `tests/Core.Tests` | проєкт xUnit, 18 тестів |

### Асинхронний імпорт

Файл читається через `FileStream` з `useAsync: true` і `JsonSerializer.DeserializeAsync`, тому під час очікування диска потік не блокується. `Task.Run` навколо синхронного читання не використовується, бо це лише переносило б блокування в інший потік. Імпортер передається в сервіс параметром (`ICatalogImporter`), як у попередніх лабах.

### Скасування

`CancellationToken` проходить увесь ланцюжок: `Main` → `ImportAsync` → `LoadAsync` → `DeserializeAsync`. У циклах викликається `ThrowIfCancellationRequested`. У `Cli` `catch (OperationCanceledException)` стоїть перед іншими обробниками. Скасувати імпорт можна двома способами:

- **Ctrl+C**: `Console.CancelKeyPress` не вбиває процес, а скасовує токен;
- **`--timeout-ms N`**: `CancelAfter`.

Два джерела зв'язано через `CancellationTokenSource.CreateLinkedTokenSource`, тому повідомлення розрізняє таймаут і дію користувача. Підписка на `CancelKeyPress` знімається у `finally` (як відписка від подій у лабі 6).

### Помилки: що чим повідомляється

| Ситуація | Тип винятку | Повідомлення | Код виходу |
|---|---|---|---|
| порушення правил домену (повторна видача, невідомий id, поганий запис у файлі) | `DomainException` | `Дані відхилено: …` | 3 |
| некоректний аргумент (порожній ISBN) | `ArgumentException` | загортається в `DomainException` з номером запису, першопричина лишається в `InnerException` | 3 |
| пошкоджений JSON | `JsonException` | `Файл пошкоджено (некоректний JSON)…` | 4 |
| файлу немає | `FileNotFoundException` | `Файл не знайдено: …` | 1 |
| інша помилка вводу-виводу | `IOException` | `Помилка читання файлу: …` | 5 |
| скасування | `OperationCanceledException` | `Імпорт скасовано…` | 2 |
| успіх | | `Імпортовано записів: N` | 0 |

`DomainException` замінила `InvalidOperationException` лише для бізнес-правил (`BookCopy`, `Loan`, `LoanLimitPolicy`, `LendingService`). Дубль id у сховищі лишився `InvalidOperationException`, бо це не правило домену, а помилка сховища.

Імпорт **атомарний**: увесь файл спочатку читається і перевіряється, тільки потім записи додаються в сховище. Якщо другий запис поганий, перший теж не потрапляє у сховище. Імпорт **ідемпотентний**: записи, id яких уже є, пропускаються, тож повторний запуск нічого не дублює.

### Запуск

```
dotnet run --project src/Cli -- async-import                         # data/sample.json
dotnet run --project src/Cli -- async-import data/broken.json        # другий запис без ISBN
dotnet run --project src/Cli -- async-import data/broken-syntax.json # обірваний JSON
dotnet run --project src/Cli -- async-import nope.json               # файлу немає
dotnet run --project src/Cli -- async-stream                         # потоковий імпорт
dotnet run --project src/Cli -- async-generate 1000000               # створює data/big.json
dotnet run --project src/Cli -- async-import data/big.json --timeout-ms 30
dotnet test tests/Core.Tests
```

Приклади виводу:

```
  Імпорт: 100%
Імпортовано записів: 11
Подій Changed: 11, час: 117 мс

Дані відхилено: Запис 2: ISBN не може бути порожнім (Parameter 'isbn')

Файл не знайдено: nope.json

Імпорт скасовано: перевищено таймаут 30 мс.
```

Імпорт 1 000 000 записів (92 МБ) триває близько 7,6 с, тож його зручно переривати через Ctrl+C: виводиться `Імпорт скасовано.`, програма завершується з кодом 2 без стектрейсу.

### Тести (xUnit)

18 тестів у `tests/Core.Tests`, усі проходять. Кожен має структуру Arrange-Act-Assert, дані задано явно, поточна дата не використовується, файли створюються у тимчасовій папці й видаляються у `finally`.

| Клас | Що перевіряється |
|---|---|
| `LendingServiceTests` | видача, повторна видача (`DomainException`), невідомий id, подія `Changed` |
| `ReportServiceTests` | `Overdue` (`[Theory]`: до дедлайну, у день дедлайну, після), стабільний порядок `TopReaders` |
| `ImportTests` | уже скасований токен, неправильний запис (номер у повідомленні, `InnerException`, порожнє сховище), ідемпотентність, зв'язаний токен, потоковий імпорт |
| `DomainTests` | `ArgumentException` проти `DomainException`, повторне закриття `Loan`, `Totals` на порожній послідовності |

### Покриття коду

```
dotnet test tests/Core.Tests --collect:"XPlat Code Coverage"
```

Загальне покриття Core за `line-rate`: **21,9 %** (208 із 949 рядків). Воно невелике, бо Core містить код попередніх лаб без unit-тестів (CSV-імпортери, файлові сховища, згенерований `AppJsonContext`). Для класів цієї лаби покриття вище:

| Клас | Покриття |
|---|---|
| `DomainException` | 100 % |
| `JsonCatalogImporter` (`LoadAsync`, `LoadStreamAsync`) | 91–100 % |
| `ImportAsync`, `ImportStreamAsync` | 100 % |
| `Loan` | 81 % |
| `BookCopy` | 72 % |

### Додаткові завдання

1. **Потоковий імпорт**: `async-stream`, `IAsyncEnumerable<BookCopy>` з `[EnumeratorCancellation]` і `await foreach … WithCancellation(ct)`. Увесь файл у пам'яті не лежить, записи додаються по одному.
2. **Скасування за таймаутом і Ctrl+C**: `CancelAfter` + `CreateLinkedTokenSource`.
3. **Прогрес**: `IProgress<int>`; власний `ConsoleProgress` друкує відсотки в тому самому потоці. Стандартний `Progress<T>` у консолі викликає підписника з пулу потоків, тому відсотки могли б з'явитися вже після підсумкового рядка.
4. **Покриття коду**: `coverlet` (`XPlat Code Coverage`), результат вище.

### Перевірка linux-x64 публікації в контейнері без .NET (опційне завдання)

```powershell
docker run --rm -it -v "${PWD}\publish\linux-x64:/app" mcr.microsoft.com/dotnet/runtime-deps:8.0 bash
cd /app
chmod +x ./Cli
./Cli
```
## Лабораторна 9. Шляхи, JSON, конфігурація, secrets

Налаштування беруться з `appsettings*.json` і можуть перекриватися (кожне наступне джерело сильніше за попередні): файл, профіль, user-secrets, змінні `CROSSAPP_`, аргументи `--Ключ=значення`. Усі команди виконуються з кореня solution у PowerShell.

### Таблиця ключів конфігурації
| Ключ | Значення за замовчуванням | Для чого | Змінна середовища |
|---|---|---|---|
| `EnvironmentName` | Production (у профілі Development: Development) | назва профілю | `CROSSAPP_EnvironmentName` |
| `Logging:MinimumLevel` | Information (Debug у Development, Warning у Production) | рівень логування | `CROSSAPP_Logging__MinimumLevel` |
| `Storage:DataPath` | `data` (у Development: `data-dev`) | тека з файлами даних; відносний шлях рахується від теки програми | `CROSSAPP_Storage__DataPath` або `CROSSAPP_DATA_PATH` |
| `Storage:FileName` | `catalog.json` | ім'я файлу колекції | `CROSSAPP_Storage__FileName` |
| `Library:LoanDays` | 14 | термін видачі в днях (звіт `report-overdue`) | `CROSSAPP_Library__LoanDays` |
| `Integration:ApiKey` | немає (лише в user-secrets) | секретний ключ; у git не потрапляє | `CROSSAPP_Integration__ApiKey` |

Пріоритет джерел (кожне наступне сильніше за попередні): `appsettings.json`, `appsettings.{профіль}.json`, user-secrets, змінні `CROSSAPP_`, аргументи `--Ключ=значення`. Профіль вибирає змінна `CROSSAPP_ENVIRONMENT` (типово Development). У змінних середовища двокрапка в ключі замінюється на `__`.

| № | Команда | Для чого |
|---|---|---|
| **1** | відкрити `src/Cli/appsettings.json` і `README.md` (таблиця ключів) | показати типові налаштування (без секретів), профілі та таблицю ключів із пріоритетом джерел |
| **2** | `dotnet run --project src/Cli -- config` | запуск з кореня solution: показати діючі налаштування і повний шлях до файлу даних |
| 2 | `cd src/Cli` | перейти в теку проєкту |
| 2 | `dotnet run -- config` | той самий запуск з іншої теки: шлях до файлу даних такий самий, бо рахується від `AppContext.BaseDirectory`, а не від поточної теки |
| 2 | `cd ..\..` | повернутись у корінь |
| **3** | `$env:CROSSAPP_DATA_PATH="$env:TEMP\crossapp-data"` | задати змінну середовища: вона перекриває `Storage:DataPath` з `appsettings.json` без зміни коду |
| 3 | `dotnet run --project src/Cli -- export` | записати 18 примірників і 13 видань у нову теку (її створює код) |
| 3 | `code "$env:TEMP\crossapp-data\catalog.json"` | відкрити новий файл: ключі в camelCase (`id`, `isbn`, `isIssued`) |
| 3 | `Remove-Item Env:CROSSAPP_DATA_PATH` | прибрати змінну, щоб вона не впливала на наступні запуски |
| **4** | відкрити `src/Core/Storage/FileBookCopyStore.cs`, метод `Flush()`, і `src/Core/Storage/JsonFile.cs`, метод `WriteAtomic` | показати атомарний запис: дані пишуться у `.tmp`, потім `File.Move(..., overwrite: true)` підміняє основний файл |
| 4 | `dotnet user-secrets list --project src/Cli` | показати, що секрет існує (лежить у `secrets.json` у профілі користувача) |
| 4 | `git grep -n "local-dev-key" -- src tests"` | довести, що секрету немає в репозиторії (вивід порожній) |
Коди завершення `import`: 0 успіх, 1 немає файлу, 3 некоректний запис, 4 пошкоджений JSON, 5 помилка вводу-виводу. Дані часу виконання лежать у `bin/.../data-dev` (git їх ігнорує); тека `data/` у корені містить лише тестові приклади.
## Лабораторна 10. Minimal API: CRUD над Core, валідація, OpenAPI (Scalar)

Друга точка входу `src/Api` працює з тим самим `Core`, що й `Cli` (Cli залишається робочим). Доменна сутність `Book` (isbn, назва, автор, рік, кількість примірників) назовні не віддається: клієнт бачить лише DTO `BookResponse`, а приймає `SaveBookRequest`. Усі команди виконуються з кореня solution у PowerShell; API запускається в окремому терміналі й працює, поки його не зупинити (Ctrl+C).

### Запуск і порт

```powershell
dotnet run --project src/Api --urls http://localhost:5080
```

Порт **5080** (зафіксований і в `src/Api/Properties/launchSettings.json`). Якщо видає `Address already in use`, закрийте попередній запуск. OpenAPI і Scalar увімкнені лише в Development (так запускає `dotnet run`):

| Що | Адреса |
|---|---|
| Scalar UI | `http://localhost:5080/scalar/v1` |
| OpenAPI-документ | `http://localhost:5080/openapi/v1.json` |
| Перевірка живості | `http://localhost:5080/health` |

### Маршрути

| Метод | Шлях | Тіло запиту | Успіх | Помилки |
|---|---|---|---|---|
| GET | `/api/books?author=...` | немає | 200 + список (фільтр за автором необов'язковий) | немає |
| GET | `/api/books/{id}` | немає | 200 + книга | 404 |
| POST | `/api/books` | `SaveBookRequest` | 201 Created + заголовок `Location` | 400 (валідація або криве тіло), 409 (такий ISBN уже є) |
| PUT | `/api/books/{id}` | `SaveBookRequest` | 200 + оновлена книга | 400, 404 |
| DELETE | `/api/books/{id}` | немає | 204 No Content | 404 |
| GET | `/health` | немає | 200 `{"status":"ok"}` | немає |

Помилки повертаються у форматі ProblemDetails (RFC 9457, `application/problem+json`) і не містять деталей виключень. Непередбачений виняток дає 500 без stack trace (`AddProblemDetails` + `UseExceptionHandler`).

### Правила валідації вхідного DTO

| Поле JSON | Правило |
|---|---|
| `isbn` | обов'язкове, до 20 символів |
| `title` | обов'язкове, до 200 символів |
| `author` | обов'язкове, до 100 символів |
| `year` | від 1450 до поточного року |
| `copies` | від 0 до 1000 |

Порушення дають 400 зі словником помилок по полях. Криве тіло (порожнє, зламаний JSON, `"year":"abc"`) теж дає 400, а не 500.

### Приклади curl

`curl.exe` (саме з `.exe`, інакше PowerShell підставить свій псевдонім). Тіла запитів лежать у `src/Api/requests/*.json`, бо лапки в PowerShell ламають inline-JSON. Перед запуском: `[Console]::OutputEncoding = [Text.Encoding]::UTF8`.

```powershell
# створити книгу: 201 Created + Location: /api/books/<id>
curl.exe -i -X POST http://localhost:5080/api/books -H "Content-Type: application/json" --data "@src/Api/requests/new-book.json"

# помилки валідації: 400 + errors по полях Isbn, Title, Author, Year, Copies
curl.exe -i -X POST http://localhost:5080/api/books -H "Content-Type: application/json" --data "@src/Api/requests/bad-book.json"

# фільтр за автором (кирилиця в URL кодується: франко = %D1%84%D1%80%D0%B0%D0%BD%D0%BA%D0%BE)
curl.exe -i "http://localhost:5080/api/books?author=%D1%84%D1%80%D0%B0%D0%BD%D0%BA%D0%BE"
```

### Команди для демонстрації

| № | Команда | Для чого |
|---|---|---|
| **1** | `dotnet run --project src/Api --urls http://localhost:5080` (перший термінал) | запустити API |
| 1 | відкрити у браузері `http://localhost:5080/scalar/v1` | Scalar UI показує всі п'ять маршрутів книг (джерело: `/openapi/v1.json`) |
| **2** | `[Console]::OutputEncoding = [Text.Encoding]::UTF8` (другий термінал) | щоб кирилиця у відповідях читалась |
| 2 | `curl.exe -i -X POST http://localhost:5080/api/books -H "Content-Type: application/json" --data "@src/Api/requests/new-book.json"` | створити запис: 201 Created, у `Location` та в тілі є `id` |
| 2 | `$id = "<id з відповіді>"` | запам'ятати id у змінній |
| 2 | `curl.exe -i "http://localhost:5080/api/books/$id"` | отримати запис за id: 200 |
| **3** | `curl.exe -i -X PUT "http://localhost:5080/api/books/$id" -H "Content-Type: application/json" --data "@src/Api/requests/update-book.json"` | PUT з правильними даними: 200, поля змінились |
| 3 | `curl.exe -i -X PUT "http://localhost:5080/api/books/$id" -H "Content-Type: application/json" --data "@src/Api/requests/empty-title.json"` | PUT з порожньою назвою: 400 з помилкою по полю `Title` |
| **4** | `curl.exe -i -X DELETE "http://localhost:5080/api/books/$id"` | видалити: 204 No Content |
| 4 | `curl.exe -i "http://localhost:5080/api/books/$id"` | той самий id після видалення: 404 |
| 4 | відкрити `src/Api/Program.cs`, рядок з `AddSingleton<IBookStore>` | показати реєстрацію сховища в DI (делегатом, а не статично) |

### Як це влаштовано

- `Core` не знає про HTTP: сховище описане інтерфейсом `IBookStore` (async-методи з `CancellationToken`), реалізація `InMemoryBookStore`.
- Сховище зареєстроване як **Singleton**: один екземпляр на весь застосунок, тому всередині потокобезпечний `ConcurrentDictionary`. На 11-му тижні реалізацію можна підмінити на EF Core, маршрути не зміняться.
- DTO відокремлені від доменної сутності: зміни всередині `Book` не ламають JSON-контракт, а приватні поля й інваріанти не потрапляють до клієнта.
- Валідація двоступенева: `SaveBookRequest.TryValidate` дає зрозумілий 400, `Book.Create` у домені є останньою лінією захисту.
- Тести `Core.Tests`: 33 (додано 9 для `Book` і `InMemoryBookStore`).

## Лабораторна 11. EF Core + SQLite: Infrastructure, міграції, зв'язок 1:N

Дані книг тепер зберігаються у файлі SQLite і переживають перезапуск API (у Лабі 10 вони жили лише в пам'яті). Додано проєкт `src/Infrastructure`. Напрям залежностей: `Api → Infrastructure → Core`. Core про EF Core нічого не знає, пакети EF підключені лише в `Infrastructure` (і `Microsoft.EntityFrameworkCore.Design` в `Api`, бо звідти запускається `dotnet ef`). Усі команди виконуються з кореня solution у PowerShell.

### Склад Infrastructure

| Файл | Призначення |
|---|---|
| `Persistence/BookRow.cs`, `CopyRow.cs` | моделі збереження (рядки таблиць `Books` і `Copies`), окремі від доменної `Book` |
| `Persistence/AppDbContext.cs` | `DbContext`: `DbSet<BookRow>`, `DbSet<CopyRow>` і налаштування Fluent API |
| `Persistence/DbSeeder.cs` | початкові дані (13 книг, 18 примірників), додаються лише в порожню базу |
| `EfBookStore.cs` | реалізація `IBookStore` поверх `AppDbContext`; рядок у доменну `Book` перетворюється лише через `Book.Create` |
| `Migrations/` | міграція `InitialCreate` (`Up`/`Down`) і знімок моделі |

### Схема бази

| Таблиця | Поля | Ключі й обмеження |
|---|---|---|
| `Books` | `Id` (TEXT, до 32), `Isbn` (TEXT, до 20), `Title` (TEXT, до 200), `Author` (TEXT, до 100), `Year` (INTEGER), `CopiesCount` (INTEGER) | PK `Id`; унікальний індекс `IX_Books_Isbn` |
| `Copies` | `Id` (INTEGER, автонумерація), `BookId` (TEXT), `InventoryNumber` (TEXT, до 32), `Condition` (TEXT, до 20), `IsIssued` (INTEGER 0/1) | PK `Id`; FK `BookId → Books.Id` з `ON DELETE CASCADE`; унікальний `IX_Copies_InventoryNumber`; індекс `IX_Copies_BookId` |

Зв'язок 1:N: одна книга має багато примірників; видалення книги видаляє її примірники. Службові таблиці EF: `__EFMigrationsHistory` (які міграції застосовані) і `__EFMigrationsLock`.

### Де лежить база

Рядок підключення в `src/Api/appsettings.json`:

```json
"ConnectionStrings": { "AppDb": "Data Source=data/app.db" }
```

Відносний шлях рахується від теки зі збіркою Api, тому і `dotnet run`, і `dotnet ef` працюють з одним файлом:
`src\Api\bin\Debug\net10.0\data\app.db`. Файли `*.db`, `*.db-shm`, `*.db-wal` у git не потрапляють (`.gitignore`), а міграції в репозиторії є.

При запуску в Development API сам застосовує міграції (`MigrateAsync`) і заповнює порожню базу прикладами. `DbContext` зареєстрований як Scoped, `IBookStore` теж Scoped (`AddScoped<IBookStore, EfBookStore>()` у `Program.cs`).

### Команди EF Core

Один раз потрібен інструмент (версія 10.x):

```powershell
dotnet tool install --global dotnet-ef --version "10.*"
dotnet ef --version
```

```powershell
# створити міграцію після зміни моделі
dotnet ef migrations add InitialCreate --project src/Infrastructure --startup-project src/Api

# застосувати міграції до бази
dotnet ef database update --project src/Infrastructure --startup-project src/Api

# скасувати останню міграцію, яка ще не застосована
dotnet ef migrations remove --project src/Infrastructure --startup-project src/Api
```

Скинути базу до початкового стану: зупинити API (Ctrl+C), закрити клієнт БД і виконати:

```powershell
Remove-Item src\Api\bin\Debug\net10.0\data\app.db*
dotnet ef database update --project src/Infrastructure --startup-project src/Api
```

Після цього база створюється заново, а сідер заповнює її при наступному запуску API.

### Команди для демонстрації

| № | Команда | Для чого |
|---|---|---|
| **1** | відкрити `src/Core/Core.csproj` і `src/Infrastructure/Infrastructure.csproj` | у Core немає пакетів EF, вони лише в Infrastructure |
| **2** | `Remove-Item src\Api\bin\Debug\net10.0\data\app.db*` | видалити базу |
| 2 | `dotnet ef database update --project src/Infrastructure --startup-project src/Api` | міграція створює таблиці `Books`, `Copies`, `__EFMigrationsHistory` (перевірити в DB Browser for SQLite) |
| **3** | `dotnet run --project src/Api --urls http://localhost:5080`, у Scalar (`/scalar/v1`) POST нової книги | 201 Created |
| 3 | відкрити `app.db` у DB Browser, таблиця `Books` | новий рядок є в базі |
| **4** | Ctrl+C, запустити API ще раз, GET списку | книга на місці, у логу немає `INSERT` від сідера |
| 4 | відкрити `src/Infrastructure/EfBookStore.cs`, метод `ToDomain` | показати перетворення рядка БД у доменну `Book` через `Book.Create` |

### Як це влаштовано

- EF Core відображає не доменну `Book`, а окремі `BookRow` і `CopyRow`: домен має приватний конструктор і інваріанти, а EF потрібні публічні властивості для запису. Так збереження не ламає домен.
- Читання (`ListAsync`, `GetByIdAsync`) виконується з `AsNoTracking()`, бо ці рядки ми не змінюємо. `UpdateAsync` і `RemoveAsync` беруть відстежуваний рядок, зміни записує `SaveChangesAsync`.
- Фільтр за автором виконується в пам'яті (`OrdinalIgnoreCase`): `LIKE` у SQLite не ігнорує регістр для кирилиці. Сортування за назвою виконується в SQL (`ORDER BY "Title"`).
- Дублікат ISBN відхиляє і API (409 при POST), і сама база (унікальний індекс, `DbUpdateException`).
- Міграції

## Порівняння режимів публікації

| RID | Режим | Розмір publish | Потрібен runtime |
|---|---|---|---|
| win-x64 | self-contained | 72 МБ | ні |
| win-x64 | framework-dependent | 196 КБ | так (.NET 8) |
| win-x64 | self-contained + single-file | 65 МБ (1 exe) | ні |
| win-x64 | self-contained + trimmed | 19 МБ | ні |
| win-x64 | self-contained + trimmed + single-file | 12 МБ (1 exe) | ні |
| linux-x64 | self-contained | 71 МБ | ні |

Framework-dependent — у каталозі лише код застосунку та його залежності, тому він маленький, але на комп'ютері користувача має бути встановлений .NET Runtime потрібної версії.
Self-contained — у публікацію додається сам .NET Runtime, тому застосунок працює без встановленого .NET на цільовій машині, але каталог значно більший.

## Multi-targeting

Проєкти `Core` і `Cli` збираються під дві цільові платформи:

    <TargetFrameworks>net8.0;net10.0</TargetFrameworks>

Після `dotnet build` у `bin/Debug/` кожного проєкту з'являються два
підкаталоги: `net8.0` і `net10.0` — проєкт компілюється окремо для кожного TFM.

У `EnvironmentInfo` є константа `BuildNote`, яка задається директивою
умовної компіляції, тому вивід відрізняється залежно від TFM:

```csharp
#if NET10_0_OR_GREATER
    private const string BuildNote = "збірка під net10.0";
#else
    private const string BuildNote = "збірка під net8.0";
#endif
```

```
dotnet run --project src/Cli -f net8.0    → Збірка : збірка під net8.0
dotnet run --project src/Cli -f net10.0   → Збірка : збірка під net10.0
```

Через кілька TFM у Cli команди `dotnet run` і `dotnet publish` потребують
параметра `-f` (інакше помилка «You must specify a target framework»).

Встановлені SDK (`dotnet --list-sdks`):

```
8.0.425 [C:\Program Files\dotnet\sdk]
10.0.401 [C:\Program Files\dotnet\sdk]
```

## Середовище

.NET SDK 8.0.425 та 10.0.401, Windows 11 x64