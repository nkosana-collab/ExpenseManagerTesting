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
}
