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
