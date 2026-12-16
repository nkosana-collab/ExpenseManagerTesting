using ExpenseManager.Core;
using NUnit.Framework;

namespace ExpenseManager.UnitTests;

public class FixedClock : IClock
{
    public DateOnly Today => new(2026, 6, 15);
}

[TestFixture]
public class ExpenseServiceTests
{
    private ExpenseService _service = null!;

    [SetUp]
    public void SetUp() => _service = new ExpenseService(new InMemoryExpenseRepository(), new FixedClock());

    [Test]
    public void Submit_ValidExpense_IsPending()
    {
        // Arrange
        var date = new DateOnly(2026, 6, 1);

        // Act
        var expense = _service.Submit("Taxi", 120m, Category.Travel, date);

        // Assert
        Assert.That(expense.Status, Is.EqualTo(ExpenseStatus.Pending));
    }

    [Test]
    public void Valid_AmountSplit_succeeds()
    {
        // Arrange:
        decimal amount = 90.00m;
        int people = 3;
        decimal expected = 30.00m;

        // Act:
        var OutcomeShares = CostSplitter.Split(amount, people);

        // Assert:
        foreach (decimal share in OutcomeShares)
        {
            Assert.That(share, Is.EqualTo(expected));
        }

    }
}
