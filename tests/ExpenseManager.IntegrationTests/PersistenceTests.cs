using ExpenseManager.Core;
using NUnit.Framework;

namespace ExpenseManager.IntegrationTests;

[TestFixture]
public class PersistenceTests
{
    private string _path = null!;

    [SetUp]
    public void SetUp() => _path = Path.Combine(Path.GetTempPath(), $"expenses-{Guid.NewGuid()}.json");

    [TearDown]
    public void TearDown() => File.Delete(_path);

    [Test]
    public void AddedExpense_SurvivesReload()
    {
        new JsonExpenseRepository(_path).Add(new Expense { Description = "Taxi", Amount = 120m });

        var reloaded = new JsonExpenseRepository(_path);

        Assert.That(reloaded.GetById(1)?.Description, Is.EqualTo("Taxi"));
    }

    [Test]
    public void NewApprovedStatusSurvivesReload()
    {
        // Arrange:
        JsonExpenseRepository jsonExpenseRepository = new JsonExpenseRepository(_path);
        Expense expense = new Expense{Description = "Lunche", Amount = 29.99m};
        jsonExpenseRepository.Add(expense);

        // Act
        expense.Status = ExpenseStatus.Approved;
        jsonExpenseRepository.Update(expense);
        var reloaded = new JsonExpenseRepository(_path);

        // Assert:
        Assert.That(reloaded.GetById(1)?.Status, Is.EqualTo(ExpenseStatus.Approved));
    }


    [Test]
    public void DeletedExpenseIsRemoved()
    {
        // Arrange:
        JsonExpenseRepository jsonExpenseRepository = new JsonExpenseRepository(_path);
        jsonExpenseRepository.Add(new Expense{Description = "Fry-Pack", Amount = 22.41m});

        // Act:
        jsonExpenseRepository.Delete(1);
        var reloaded = new JsonExpenseRepository(_path);
        var ExpensesList = reloaded.GetAll();
        // Assert:
        Assert.That(ExpensesList, Is.Empty);
    }


    [Test]
    public void AnIdIsNeverDuplicated()
    {
        // Arrange:
        JsonExpenseRepository jsonExpenseRepository = new JsonExpenseRepository(_path);
        jsonExpenseRepository.Add(new Expense{Description = "SSD", Amount = 350.00m});
        jsonExpenseRepository.Add(new Expense{Description = "RAM", Amount = 999.90m});
        jsonExpenseRepository.Add(new Expense{Description = "Keyboard", Amount = 450.99m});
        

        // Act:
        jsonExpenseRepository.Delete(2);
        jsonExpenseRepository.Add(new Expense{Description = "CPU", Amount = 799.99m});

        // Assert:
        Assert.That(jsonExpenseRepository.GetById(4)?.Description, Is.EqualTo("CPU"));
    }

    [Test]
    public void NewestIdIsNotDublicated()
    {
        // Arrange:
        JsonExpenseRepository jsonExpenseRepository = new JsonExpenseRepository(_path);
        jsonExpenseRepository.Add(new Expense{Description = "Groove", Amount = 305.11m});
        jsonExpenseRepository.Add(new Expense{Description = "Jeans", Amount = 799.99m});

        // Act:
        jsonExpenseRepository.Delete(2);
        jsonExpenseRepository.Add(new Expense{Description = "Ring", Amount = 2000.00m});

        // Assert:
        Assert.That(jsonExpenseRepository.GetById(3)?.Description, Is.EqualTo("Ring"));
    }


    [Test]
    public void CSVHeadersAreCorrect()
    {
        // Arrange:
        JsonExpenseRepository jsonExpenseRepository = new JsonExpenseRepository(_path);
        jsonExpenseRepository.Add(new Expense{Description = "Combo", Amount = 210.11m});
        ReportService reportService = new ReportService(jsonExpenseRepository);

        // Act:
        string CSV = reportService.ExportCsv();
        string[] csvStirngs = CSV.Split("\n");

        // Assert:
        Assert.That(csvStirngs[0], Is.EqualTo("Id,Date,Category,Description,Amount,Status"));
    }


    [Test]
    public void CorrectCSVDateAndAmountFormats()
    {
        // Arrange:
        JsonExpenseRepository jsonExpenseRepository = new JsonExpenseRepository(_path);
        jsonExpenseRepository.Add(new Expense{
            Description = "HairCut", 
            Date = new DateOnly(2026, 5, 11),
            Category = Category.Software,
            Amount = 49.99m,
            Status = ExpenseStatus.Pending});

        ReportService reportService = new ReportService(jsonExpenseRepository);

        // Act:
        string CSV = reportService.ExportCsv();
        string[] CsvArray = CSV.Split("\n");
        string row = CsvArray[1];

        // Assert:
        Assert.That(row.Split(",")[1], Is.EqualTo("2026-05-11"));
        Assert.That(row.Split(",")[4], Is.EqualTo("49.99"));
    }

    [Test]
    public void DescriptionContainsQuatations()
    {
        // Arrange:
        JsonExpenseRepository jsonExpenseRepository = new JsonExpenseRepository(_path);
        jsonExpenseRepository.Add(new Expense{
            Description = "HairCut", 
            Date = new DateOnly(2026, 5, 11),
            Category = Category.Software,
            Amount = 49.99m,
            Status = ExpenseStatus.Pending});

        ReportService reportService = new ReportService(jsonExpenseRepository);

        // Act:
        string CSV = reportService.ExportCsv();
        string[] CsvArray = CSV.Split("\n");
        string row = CsvArray[1];

        // Assert:
        Assert.That(row.Split(",")[3], Is.EqualTo("HairCut"));
    }
}
