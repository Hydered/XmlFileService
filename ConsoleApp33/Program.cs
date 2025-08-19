using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Xml.Linq;

public class XmlFileService
{
    public async Task<XDocument> ReadFromFileAsync(string filePath)
    {
        using var fileStream = File.OpenRead(filePath);
        return await XDocument.LoadAsync(fileStream, LoadOptions.None, default);
    }

    public async Task WriteToFileAsync(string filePath, XDocument xmlDoc)
    {
        using var fileStream = File.Create(filePath);
        await xmlDoc.SaveAsync(fileStream, SaveOptions.None, default);
    }
}

public class XmlDataProcessor
{
    private readonly XmlFileService _fileService;

    public XmlDataProcessor(XmlFileService fileService)
    {
        _fileService = fileService;
    }

    public async Task<List<XElement>> FilterElementsAsync(string filePath, Func<XElement, bool> predicate)
    {
        var doc = await _fileService.ReadFromFileAsync(filePath);
        return doc.Root?.Elements().Where(predicate).ToList() ?? new List<XElement>();
    }

    public async Task<List<XElement>> GetSortedElementsAsync(string filePath, Func<XElement, string> keySelector)
    {
        var doc = await _fileService.ReadFromFileAsync(filePath);
        return doc.Root?.Elements().OrderBy(keySelector).ToList() ?? new List<XElement>();
    }

    public async Task<Dictionary<string, List<XElement>>> GroupElementsAsync(string filePath, Func<XElement, string> keySelector)
    {
        var doc = await _fileService.ReadFromFileAsync(filePath);
        return doc.Root?.Elements().GroupBy(keySelector).ToDictionary(g => g.Key, g => g.ToList())
               ?? new Dictionary<string, List<XElement>>();
    }

    public async Task<List<string>> ProjectElementsAsync(string filePath, Func<XElement, string> selector)
    {
        var doc = await _fileService.ReadFromFileAsync(filePath);
        return doc.Root?.Elements().Select(selector).ToList() ?? new List<string>();
    }
}

class Program
{
    static async Task Main(string[] args)
    {
        var libraryXml = new XDocument(
            new XElement("Библиотека",
                new XElement("Книга",
                    new XElement("Название", "Война и мир"),
                    new XElement("Автор", "Лев Толстой"),
                    new XElement("Цена", "1200"),
                    new XElement("Жанр", "Классика")
                ),
                new XElement("Книга",
                    new XElement("Название", "Преступление и наказание"),
                    new XElement("Автор", "Фёдор Достоевский"),
                    new XElement("Цена", "950"),
                    new XElement("Жанр", "Классика")
                ),
                new XElement("Книга",
                    new XElement("Название", "Мастер и Маргарита"),
                    new XElement("Автор", "Михаил Булгаков"),
                    new XElement("Цена", "1100"),
                    new XElement("Жанр", "Фантастика")
                )
            )
        );

        var fileService = new XmlFileService();
        var processor = new XmlDataProcessor(fileService);
        const string filePath = "books.xml";

        await fileService.WriteToFileAsync(filePath, libraryXml);

        var expensiveBooks = await processor.FilterElementsAsync(
            filePath, e => int.Parse(e.Element("Цена").Value) > 1000);

        Console.WriteLine("Дорогие книги:");
        foreach (var book in expensiveBooks)
        {
            Console.WriteLine($"{book.Element("Название").Value} - {book.Element("Цена").Value} руб.");
        }

        var sortedBooks = await processor.GetSortedElementsAsync(
            filePath, e => e.Element("Название").Value);

        Console.WriteLine("\nКниги по алфавиту:");
        foreach (var book in sortedBooks)
        {
            Console.WriteLine(book.Element("Название").Value);
        }

        var booksByGenre = await processor.GroupElementsAsync(
            filePath, e => e.Element("Жанр").Value);

        Console.WriteLine("\nКниги по жанрам:");
        foreach (var group in booksByGenre)
        {
            Console.WriteLine($"\nЖанр: {group.Key}");
            foreach (var book in group.Value)
            {
                Console.WriteLine($"{book.Element("Название").Value}");
            }
        }

        var bookTitles = await processor.ProjectElementsAsync(
            filePath, e => e.Element("Название").Value);

        Console.WriteLine("\nВсе названия книг:");
        foreach (var title in bookTitles)
        {
            Console.WriteLine(title);
        }
    }
}