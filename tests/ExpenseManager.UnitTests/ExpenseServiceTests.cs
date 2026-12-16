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
    public void Valid_AmountSplit_SplitsEqually()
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



    [Test]
    public void ExtraCents_GoToFirstPeople_OneEach()
    {
        // Arrange:
        decimal amount = 100.00m;
        int people = 3;
        decimal ExpectedBalance1 = 33.34m;
        decimal ExpectedBalance2 = 33.33m;
        decimal ExpectedBalance3 = 33.33m;

        // Act:
        var OutcomeShares = CostSplitter.Split(amount, people);

        // Assert:
        Assert.That(OutcomeShares[0], Is.EqualTo(ExpectedBalance1));
        Assert.That(OutcomeShares[1], Is.EqualTo(ExpectedBalance2));
        Assert.That(OutcomeShares[2], Is.EqualTo(ExpectedBalance3));
    }


    [TestCase(0, 100.00)]
    [TestCase(4, 0)]
    [TestCase(3, -1)]
    public void Invalid_Inputs_fails(int people, decimal amount)
    {
      
        // Act & Assert:
        Assert.Throws<ArgumentOutOfRangeException>(() => CostSplitter.Split(amount, people));
    }
}
