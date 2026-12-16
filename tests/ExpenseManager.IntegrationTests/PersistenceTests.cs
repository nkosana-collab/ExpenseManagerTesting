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
}
