\# CrossApp

Наскрізний проєкт з крос-платформного програмування.

Предметна область: Бібліотека. Сутності: Book, BookCopy, Reader, Loan.

Призначення: облік видач примірників книг читачам і повернень.



\## Запуск

dotnet build

dotnet run --project src/Cli



\## Середовище

.NET SDK 8.0.400, Windows 11 Pro x64 (RID: win-x64)


\## Додаткове завдання: self-contained публікація під різні RID

| RID | Розмір publish (байти) | Розмір (МБ) |

|---|---|---|

| win-x64 | 74 072 552 | ≈ 70.64 МБ |

| linux-x64 | 73 986 213 | ≈ 70.56 МБ |



Розміри практично однакові, оскільки self-contained публікація включає повний .NET runtime незалежно від цільової платформи.

## Формат вхідних даних (lab03)

Файл `data/sample.csv`:

- роздільник колонок: крапка з комою (`;`)
- перший рядок — заголовок `id;isbn;title;year;author`
- кодування: UTF-8
- колонка `author` необов'язкова (у рядку 4 або 5 колонок)
- порожні рядки та рядки, що починаються з `#`, ігноруються
- рік — ціле число від 1450 до поточного року

Запуск:

    dotnet run --project src/Cli
    dotnet run --project src/Cli -- data/broken.csv
    
    ## Додаткові формати (lab03, додаткове завдання)

- `data/sample.json` — масив JSON-об'єктів `BookDto`; імпортер обирається за розширенням (`.csv` / `.json`)
- `data/mixed.csv` — рядки з префіксом типу: `B;id;isbn;title;year[;author]` — книга, `R;id;fullName[;email]` — читач

Запуск:

    dotnet run --project src/Cli -- data/sample.json
    dotnet run --project src/Cli -- data/mixed.csv --mixed

Після імпорту виводиться статистика: усього / прийнято / пропущено / % помилок.

## Лабораторна 4 — доменна модель (Бібліотека)

Інваріанти:
- Id примірника, Id видачі, ISBN, Id читача не порожні — `ArgumentException` — `BookCopy.Create`, `Loan.Open`, `Loan.FromDto`
- Примірник не можна видати повторно — `InvalidOperationException` — `BookCopy.Issue`
- Примірник не можна повернути, якщо він не виданий — `InvalidOperationException` — `BookCopy.Return`
- Дата повернення не раніша за дату видачі — `ArgumentOutOfRangeException` — `Loan.Close`, `Loan.FromDto`
- Закриту видачу не можна змінювати повторно — `InvalidOperationException` — `Loan.Close`, `Loan.MarkLost`
- Дозволені переходи Open→Returned, Open→Lost, Lost→Returned — `InvalidOperationException` — `Loan.EnsureTransition`
- Не більше 5 відкритих видач на читача — `InvalidOperationException` — `LendingService.IssueCopy`
- ISBN книги має містити 10 або 13 цифр — `ArgumentException` — `Book.Create`
## Лаб. 5: сховище
IBookCopyStore: контракт сховища (List, GetById, Add, Update, Remove).
Реалізації: InMemoryBookCopyStore (в пам'яті) і FileBookCopyStore (JSON-файл).
LendingService залежить лише від інтерфейсу, сховище вибирається в LendingDemo (ручний DI).
Запуск: dotnet run --project src/Cli -- --lending [--file]
$text = @'

## Лабораторна робота 7. Звіти через LINQ

Звіти реалізовано в `Core/Reports/ReportService.cs` (статичний клас, лише LINQ to Objects). Кожен метод приймає `IEnumerable<T>`, повертає `IReadOnlyList` з DTO та закінчується `ToList()`.

| Команда | Звіт | Оператори |
| --- | --- | --- |
| `report-top` | топ-N читачів за кількістю видач | GroupBy, Select, OrderByDescending, ThenBy, Take |
| `report-overdue` | прострочені видачі | Where, Select (DTO), Where, OrderByDescending, ThenBy |
| `report-groups` | видання за десятиліттям | GroupBy, OrderBy, Select |
| `report-sum` | агрегати за примірниками | GroupBy, Select, Count, Average, Max |
| `report-deferred` | демо відкладеного виконання | Where, Count, ToList |
| `report-empty` | звіти на порожньому джерелі | усі звіти |

Запуск: `dotnet run --project src/Cli -- report-top`.

### Відкладене виконання

Запит `Where` лише описується в момент оголошення і виконується тоді, коли його перебирають або викликають завершальний оператор. У `report-deferred` перший `Count()` дає 8, після додавання примірника в джерело другий `Count()` виконує запит заново і дає 9, бо запит завжди бачить поточний стан джерела. `ToList()` виконує запит один раз і відв'язує результат від джерела: знімок містить 9 елементів і не змінюється після `Clear()`, тоді як сам запит після очищення бачить 0.
'@
[System.IO.File]::AppendAllText("$PWD\README.md", $text, [System.Text.UTF8Encoding]::new($false))

git add .
git commit -m "lab07: LINQ reports (top readers, overdue, books by decade, copy totals), deferred execution demo"
git push
## Лабораторна робота 8. Тести та асинхронний імпорт

Тести: `tests/Core.Tests` (xUnit, посилається лише на Core), запуск `dotnet test`. Порушення бізнес-правил кидають `DomainException`, некоректні аргументи лишаються за `ArgumentException`.

Асинхронний імпорт: `LendingService.ImportAsync(ICopyImporter, path, progress, ct)`. Читання й перевірка всього файлу відбуваються до змін у сховищі (все або нічого); примірники з уже наявним id пропускаються (ідемпотентність). `JsonCopyImporter` читає через `FileStream` з `useAsync: true`.

Запуск демо: `dotnet run --project src/Cli -- --async [файл.json] [--slow] [--timeout N] [--stream]`. Ctrl+C і таймаут скасовують імпорт; коди виходу: 0 успіх, 3 скасовано, 4 доменна помилка, 5 технічна помилка.

## Конфігурація (лабораторна 9)

Налаштування читаються з кількох джерел; кожне наступне перекриває попереднє:

| Пріоритет | Джерело | Приклад |
|---|---|---|
| 1 (найнижчий) | appsettings.json | Storage:DataPath = data |
| 2 | appsettings.{Профіль}.json | Logging:MinimumLevel = Debug |
| 3 | user-secrets | Integration:ApiKey |
| 4 | змінні середовища з префіксом CROSSAPP_ | CROSSAPP_Storage__DataPath |
| 5 | проста змінна CROSSAPP_DATA_PATH | абсолютний шлях до каталогу даних |
| 6 (найвищий) | аргументи командного рядка | --Storage:DataPath=... |

Профіль обирає змінна CROSSAPP_ENVIRONMENT (за замовчуванням Development).
Development: рівень логу Debug, дані в каталозі data. Production: рівень Warning, дані в каталозі data-prod.

### Ключі

| Ключ | Змінна середовища | За замовчуванням | Призначення |
|---|---|---|---|
| Storage:DataPath | CROSSAPP_Storage__DataPath (або CROSSAPP_DATA_PATH) | data | каталог даних |
| Storage:FileName | CROSSAPP_Storage__FileName | catalog.json | файл примірників |
| Storage:BooksFileName | CROSSAPP_Storage__BooksFileName | books.json | файл видань |
| Library:LoanDays | CROSSAPP_Library__LoanDays | 14 | строк видачі в днях |
| Logging:MinimumLevel | CROSSAPP_Logging__MinimumLevel | Information | докладність логу |
| Integration:ApiKey | CROSSAPP_Integration__ApiKey | не задано | навчальний секрет (user-secrets), у репозиторії його немає |

У назві змінної середовища двокрапку замінює подвійне підкреслення.

### Секрет

    dotnet user-secrets set "Integration:ApiKey" "<значення>" --project src/Cli

### Приклади

PowerShell:

    $env:CROSSAPP_DATA_PATH = "$env:TEMP\crossapp-data"
    $env:CROSSAPP_Library__LoanDays = "7"
    $env:CROSSAPP_ENVIRONMENT = "Production"
    dotnet run --project src/Cli -- --config

bash:

    export CROSSAPP_DATA_PATH="/tmp/crossapp-data"
    export CROSSAPP_Library__LoanDays=7
    export CROSSAPP_ENVIRONMENT=Production
    dotnet run --project src/Cli -- --config

### Команди

    dotnet run --project src/Cli -- --config    # ефективні налаштування (секрет: лише довжина)
    dotnet run --project src/Cli -- --export    # колекція видань і примірників у JSON
    dotnet run --project src/Cli -- --load      # читання цих файлів назад з перевіркою
## Лабораторна 10: HTTP API (Minimal API)

Запуск: `dotnet run --project src/Api` (порт 5080, профіль Development). Scalar: http://localhost:5080/scalar/v1, OpenAPI: http://localhost:5080/swagger/v1/swagger.json (лише в Development).

| Метод | Шлях | Коди |
|---|---|---|
| GET | /api/books?author=&search=&page=&pageSize= | 200 ({ items, total, page, pageSize }), 400 |
| GET | /api/books/{id} | 200, 404 |
| POST | /api/books | 201 (Location), 400, 409 (дубль ISBN) |
| PUT | /api/books/{id} | 200, 400, 404, 409 |
| DELETE | /api/books/{id} | 204, 404 |

Приклад (PowerShell): `curl.exe -i http://localhost:5080/api/books?page=1`. Запити також у `src/Api/Api.http`.
Тести: `dotnet test` (Core.Tests та інтеграційні Api.Tests).

