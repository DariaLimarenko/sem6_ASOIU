# Семинар №6. Рефакторинг и принципы SOLID

## Тема работы

Рефакторинг класса `LibraryService` с применением принципов чистого кода, DRY, KISS, YAGNI и SOLID.

## Цель работы

Целью работы является обнаружение нарушений принципов проектирования в исходном классе `LibraryService`, объяснение найденных проблем и выполнение рефакторинга без изменения внешнего поведения программы.

В ходе работы необходимо:

- найти нарушения принципов SOLID, DRY, KISS и YAGNI;
- объяснить, какой принцип нарушен в каждом случае;
- выполнить рефакторинг кода;
- привести список применённых приёмов рефакторинга;
- проверить, что программа после рефакторинга работает корректно.

---

## Исходное задание

В исходном коде был дан класс `LibraryService`, в котором намеренно допущено несколько нарушений принципов проектирования.

Исходный класс выполнял следующие действия:

- хранил элементы библиотеки;
- добавлял книги;
- добавлял журналы;
- проверял корректность входных данных;
- записывал лог в файл;
- выводил отчёт в консоль;
- сохранял отчёт в файл.

Также в исходном коде использовались:

- `List<object>`;
- анонимные типы;
- рефлексия через `GetType().GetProperty(...)`;
- прямые вызовы `File.AppendAllText`;
- прямой вызов `File.WriteAllText`.

Такой код работает, но его трудно сопровождать, расширять и тестировать.

---

## Исходный код

```csharp
class LibraryService
{
    private List<object> _items = new List<object>();

    public void AddBook(string title, string author, int year)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Название не может быть пустым");
        if (string.IsNullOrWhiteSpace(author))
            throw new ArgumentException("Автор не может быть пустым");
        if (year < 1000 || year > DateTime.Now.Year)
            throw new ArgumentException("Некорректный год издания");

        _items.Add(new { Type = "Book", Title = title, Author = author, Year = year });

        File.AppendAllText("library.log",
            $"{DateTime.Now:u}: Добавлена книга «{title}»\n");
    }

    public void AddMagazine(string title, int issueNumber)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Название не может быть пустым");
        if (issueNumber <= 0)
            throw new ArgumentException("Номер выпуска должен быть положительным");

        _items.Add(new { Type = "Magazine", Title = title, IssueNumber = issueNumber });

        File.AppendAllText("library.log",
            $"{DateTime.Now:u}: Добавлен журнал «{title}»\n");
    }

    public void PrintReport()
    {
        Console.WriteLine($"=== Отчёт: {_items.Count} элементов ===");

        foreach (var item in _items)
        {
            string title = item.GetType().GetProperty("Title")?.GetValue(item)?.ToString()
                           ?? "Без названия";
            bool isBook = item.GetType().GetProperty("Author") != null;
            Console.WriteLine(isBook ? $"Книга: {title}" : $"Журнал: {title}");
        }

        File.WriteAllText("report.txt",
            $"Всего элементов: {_items.Count}\nДата: {DateTime.Now:u}");
    }
}
```

---

## Найденные нарушения

| Место в исходном коде | Нарушенный принцип | Объяснение нарушения | Способ исправления |
|---|---|---|---|
| Класс `LibraryService` одновременно хранит данные, валидирует, логирует и формирует отчёт | SRP | У класса несколько ответственностей и несколько причин для изменения | Ответственности разделены между отдельными классами |
| Проверка названия дублируется в `AddBook` и `AddMagazine` | DRY | Один и тот же код проверки названия повторяется два раза | Проверка вынесена в отдельный метод `ValidateTitle()` |
| Используется `List<object>` | OCP | При добавлении нового типа элемента нужно менять существующий код | Введён абстрактный класс `LibraryItem` |
| Используется рефлексия `GetType().GetProperty(...)` | OCP / KISS | Код становится сложным и плохо расширяемым | Использован полиморфизм через метод `GetDisplayInfo()` |
| `File.AppendAllText` используется прямо в методах добавления | DIP | Бизнес-логика зависит от конкретного способа логирования | Введён интерфейс `ILogger` |
| `File.WriteAllText` находится внутри `PrintReport()` | SRP | Метод одновременно выводит отчёт и сохраняет его в файл | Экспорт отчёта вынесен в отдельный класс `FileReportExporter` |

---

## Подробное объяснение нарушений

### 1. Нарушение SRP

Принцип SRP означает, что у класса должна быть одна причина для изменения.

В исходном коде `LibraryService` выполнял сразу несколько задач:

- хранил данные;
- валидировал данные;
- создавал библиотечные элементы;
- логировал действия;
- выводил отчёт;
- сохранял отчёт в файл.

Это плохо, потому что изменение любой из этих частей требует изменения одного и того же класса.

Например:

- изменился формат отчёта — меняется `LibraryService`;
- изменился способ логирования — меняется `LibraryService`;
- изменились правила валидации — снова меняется `LibraryService`.

После рефакторинга эти обязанности были разделены между отдельными классами.

---

### 2. Нарушение DRY

Принцип DRY означает: не повторяйся.

В исходном коде проверка названия повторялась в двух методах:

```csharp
if (string.IsNullOrWhiteSpace(title))
    throw new ArgumentException("Название не может быть пустым");
```

Эта проверка встречалась и в `AddBook`, и в `AddMagazine`.

Если бы правило проверки названия изменилось, пришлось бы менять код в двух местах. Это увеличивает риск ошибки.

После рефакторинга проверка была вынесена в отдельный метод:

```csharp
private void ValidateTitle(string title)
{
    if (string.IsNullOrWhiteSpace(title))
        throw new ArgumentException("Название не может быть пустым");
}
```

Теперь правило находится в одном месте.

---

### 3. Нарушение OCP

Принцип OCP означает, что программная сущность должна быть открыта для расширения, но закрыта для изменения.

В исходном коде элементы библиотеки хранились так:

```csharp
private List<object> _items = new List<object>();
```

А тип элемента определялся через рефлексию:

```csharp
bool isBook = item.GetType().GetProperty("Author") != null;
```

Если добавить новый тип элемента, например DVD или аудиокнигу, придётся изменять метод `PrintReport()`.

После рефакторинга был введён абстрактный класс `LibraryItem` и метод `GetDisplayInfo()`.

Теперь каждый тип элемента сам определяет, как он отображается.

---

### 4. Нарушение DIP

Принцип DIP означает, что классы верхнего уровня не должны зависеть от деталей реализации. Они должны зависеть от абстракций.

В исходном коде логирование было жёстко связано с файлом:

```csharp
File.AppendAllText("library.log", ...);
```

Это значит, что `LibraryService` напрямую зависит от файловой системы.

После рефакторинга был введён интерфейс:

```csharp
interface ILogger
{
    void Log(string message);
}
```

Теперь `LibraryService` зависит не от конкретного файла, а от абстракции `ILogger`.

---

## Отрефакторенный код

```csharp
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

abstract class LibraryItem
{
    public string Title { get; }

    protected LibraryItem(string title)
    {
        Title = title;
    }

    public abstract string GetDisplayInfo();
}

class Book : LibraryItem
{
    public string Author { get; }
    public int Year { get; }

    public Book(string title, string author, int year) : base(title)
    {
        Author = author;
        Year = year;
    }

    public override string GetDisplayInfo()
    {
        return $"Книга: {Title}";
    }
}

class Magazine : LibraryItem
{
    public int IssueNumber { get; }

    public Magazine(string title, int issueNumber) : base(title)
    {
        IssueNumber = issueNumber;
    }

    public override string GetDisplayInfo()
    {
        return $"Журнал: {Title}";
    }
}

class LibraryItemValidator
{
    private const int MinBookYear = 1000;

    public void ValidateBook(string title, string author, int year)
    {
        ValidateTitle(title);

        if (string.IsNullOrWhiteSpace(author))
            throw new ArgumentException("Автор не может быть пустым");

        if (year < MinBookYear || year > DateTime.Now.Year)
            throw new ArgumentException("Некорректный год издания");
    }

    public void ValidateMagazine(string title, int issueNumber)
    {
        ValidateTitle(title);

        if (issueNumber <= 0)
            throw new ArgumentException("Номер выпуска должен быть положительным");
    }

    private void ValidateTitle(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Название не может быть пустым");
    }
}

interface ILogger
{
    void Log(string message);
}

class FileLogger : ILogger
{
    private readonly string _filePath;

    public FileLogger(string filePath)
    {
        _filePath = filePath;
    }

    public void Log(string message)
    {
        File.AppendAllText(_filePath, $"{DateTime.Now:u}: {message}\n");
    }
}

class LibraryReportPrinter
{
    public void Print(IEnumerable<LibraryItem> items)
    {
        var itemList = items.ToList();

        Console.WriteLine($"=== Отчёт: {itemList.Count} элементов ===");

        foreach (var item in itemList)
        {
            Console.WriteLine(item.GetDisplayInfo());
        }
    }
}

interface IReportExporter
{
    void Export(IEnumerable<LibraryItem> items);
}

class FileReportExporter : IReportExporter
{
    private readonly string _filePath;

    public FileReportExporter(string filePath)
    {
        _filePath = filePath;
    }

    public void Export(IEnumerable<LibraryItem> items)
    {
        var itemList = items.ToList();

        string content =
            $"Всего элементов: {itemList.Count}\n" +
            $"Дата: {DateTime.Now:u}";

        File.WriteAllText(_filePath, content);
    }
}

class LibraryService
{
    private readonly List<LibraryItem> _items = new();

    private readonly LibraryItemValidator _validator;
    private readonly ILogger _logger;
    private readonly LibraryReportPrinter _reportPrinter;
    private readonly IReportExporter _reportExporter;

    public LibraryService(
        LibraryItemValidator validator,
        ILogger logger,
        LibraryReportPrinter reportPrinter,
        IReportExporter reportExporter)
    {
        _validator = validator;
        _logger = logger;
        _reportPrinter = reportPrinter;
        _reportExporter = reportExporter;
    }

    public void AddBook(string title, string author, int year)
    {
        _validator.ValidateBook(title, author, year);

        var book = new Book(title, author, year);
        _items.Add(book);

        _logger.Log($"Добавлена книга «{title}»");
    }

    public void AddMagazine(string title, int issueNumber)
    {
        _validator.ValidateMagazine(title, issueNumber);

        var magazine = new Magazine(title, issueNumber);
        _items.Add(magazine);

        _logger.Log($"Добавлен журнал «{title}»");
    }

    public void PrintReport()
    {
        _reportPrinter.Print(_items);
        _reportExporter.Export(_items);
    }
}

class Program
{
    static void Main()
    {
        var validator = new LibraryItemValidator();
        var logger = new FileLogger("library.log");
        var printer = new LibraryReportPrinter();
        var exporter = new FileReportExporter("report.txt");

        var libraryService = new LibraryService(
            validator,
            logger,
            printer,
            exporter);

        libraryService.AddBook("Война и мир", "Л. Н. Толстой", 1869);
        libraryService.AddMagazine("Наука и жизнь", 5);

        libraryService.PrintReport();
    }
}
```

---

## Итоговая структура программы

После рефакторинга в программе появились следующие классы и интерфейсы:

| Класс или интерфейс | Назначение |
|---|---|
| `LibraryItem` | Абстрактный базовый класс для библиотечных элементов |
| `Book` | Класс книги |
| `Magazine` | Класс журнала |
| `LibraryItemValidator` | Класс для проверки корректности данных |
| `ILogger` | Интерфейс логирования |
| `FileLogger` | Реализация логирования в файл |
| `LibraryReportPrinter` | Класс для вывода отчёта в консоль |
| `IReportExporter` | Интерфейс экспорта отчёта |
| `FileReportExporter` | Реализация экспорта отчёта в файл |
| `LibraryService` | Основной сервис библиотеки |
| `Program` | Точка входа в программу |

---

## Как были исправлены нарушения

### Исправление SRP

Класс `LibraryService` больше не выполняет все действия самостоятельно.

Теперь:

- `LibraryItemValidator` отвечает за валидацию;
- `FileLogger` отвечает за логирование;
- `LibraryReportPrinter` отвечает за вывод отчёта;
- `FileReportExporter` отвечает за сохранение отчёта;
- `LibraryService` только координирует работу этих классов.

---

### Исправление DRY

Повторяющаяся проверка названия была вынесена в метод `ValidateTitle()`.

Это позволило убрать дублирование кода.

---

### Исправление OCP

Вместо `List<object>` используется:

```csharp
private readonly List<LibraryItem> _items = new();
```

Вместо рефлексии используется полиморфизм:

```csharp
Console.WriteLine(item.GetDisplayInfo());
```

Теперь для добавления нового типа элемента достаточно создать новый класс-наследник `LibraryItem`.

---

### Исправление DIP

`LibraryService` получает зависимости через конструктор:

```csharp
public LibraryService(
    LibraryItemValidator validator,
    ILogger logger,
    LibraryReportPrinter reportPrinter,
    IReportExporter reportExporter)
```

Теперь сервис зависит от абстракций `ILogger` и `IReportExporter`, а не от конкретных файловых операций.

---

## Применённые приёмы рефакторинга

| Приём рефакторинга | Где применён |
|---|---|
| Rename | Использованы осмысленные имена классов, методов и переменных |
| Extract Method | Проверка названия вынесена в метод `ValidateTitle()` |
| Extract Class | Выделены классы `LibraryItemValidator`, `LibraryReportPrinter`, `FileReportExporter`, `FileLogger` |
| Replace Conditional with Polymorphism | Проверка типа через рефлексию заменена методом `GetDisplayInfo()` |
| Introduce Dependency | Зависимости передаются через конструктор |
| Replace Magic Number with Constant | Минимальный год издания книги вынесен в константу `MinBookYear` |

---

## Проверка работы программы

Для запуска программы использовалась команда:

```bash
dotnet run
```

После запуска программа выводит в консоль:

```text
=== Отчёт: 2 элементов ===
Книга: Война и мир
Журнал: Наука и жизнь
```

Также создаются файлы:

```text
library.log
report.txt
```

Файл `library.log` содержит записи о добавленных элементах:

```text
Добавлена книга «Война и мир»
Добавлен журнал «Наука и жизнь»
```

Файл `report.txt` содержит отчёт:

```text
Всего элементов: 2
Дата: ...
```

---

## Проверка сохранения поведения

Рефакторинг должен изменять внутреннюю структуру кода, но не должен менять внешнее поведение программы.

После рефакторинга программа по-прежнему:

- добавляет книгу;
- добавляет журнал;
- выводит отчёт в консоль;
- записывает лог в файл;
- создаёт файл отчёта.

Следовательно, внешнее поведение программы сохранилось.

---

## Вывод

В ходе выполнения работы были обнаружены и исправлены нарушения принципов SRP, DRY, OCP и DIP.

Исходный класс `LibraryService` был перегружен обязанностями, использовал дублирование кода, зависел от конкретных файловых операций и применял `List<object>` вместе с рефлексией.

После рефакторинга:

- обязанности были разделены между отдельными классами;
- дублирование валидации было устранено;
- вместо `List<object>` была введена иерархия `LibraryItem`;
- рефлексия была заменена полиморфизмом;
- логирование было вынесено за интерфейс `ILogger`;
- экспорт отчёта был вынесен за интерфейс `IReportExporter`.

В результате код стал более читаемым, расширяемым и удобным для сопровождения.

Программа сохранила исходное внешнее поведение: она добавляет книгу и журнал, выводит отчёт, записывает лог и создаёт файл отчёта.
