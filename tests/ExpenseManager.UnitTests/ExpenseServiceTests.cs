using System.Net.Security;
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
    public void TeamLeadApprovalOfPendingAuthorizedAmountSucceeds()
    {
        // Arrange:
        Role role = Role.TeamLead;
        Expense expense = _service.Submit("Shoes", 5000.00m, Category.Training, new DateOnly(2026, 4, 1));

        // Act:
        Assert.That(expense.Status, Is.EqualTo(ExpenseStatus.Pending));
        _service.Approve(expense.Id, role);

        // Assert:
        Assert.That(expense.Status, Is.EqualTo(ExpenseStatus.Approved));
    }


    [Test]
    public void TeamLeadApprovalOfPendingUnauthorizedAmountFails()
    {
        // Arrange:
        Role role = Role.TeamLead;
        Expense expense = _service.Submit("PartyPack", 5000.01m, Category.Office, new DateOnly(2026, 2, 7));

        // Act & Assert:
        Assert.That(expense.Status, Is.EqualTo(ExpenseStatus.Pending));
        Assert.Throws<UnauthorizedAccessException>(() => _service.Approve(expense.Id, role));
    }


    public static decimal[] Amounts = [4999.00m ,5000.00m, 5000.01m, 5000.02m];
    [TestCaseSource(nameof(Amounts))]
    public void ManagerApprovalOfPendingAlwaysSucceeds(decimal amount)
    {
        // Arrange:
        Role role = Role.Manager;
        Expense expense = _service.Submit("Payments", amount, Category.Office, new DateOnly(2026, 4, 2));

        // Act:
        Assert.That(expense.Status, Is.EqualTo(ExpenseStatus.Pending));
        _service.Approve(expense.Id, role);

        // Assert:
        Assert.That(expense.Status, Is.EqualTo(ExpenseStatus.Approved));
    }


    [Test]
    public void EmployeeApprovalsAreRejected()
    {
        // Arrange:
        Role role = Role.Employee;
        Expense expense = _service.Submit("Lunch", 10.00m, Category.Meals, new DateOnly(2026, 5, 6));

        // Act and Assert:
        Assert.That(expense.Status, Is.EqualTo(ExpenseStatus.Pending));
        Assert.Throws<UnauthorizedAccessException>(() => _service.Approve(expense.Id, role));
    }

    [Test]
    public void EmployeeRejectionsAreRejected()
    {
        // Arrange:
        Role role = Role.Employee;
        Expense expense = _service.Submit("Lunch", 15.00m, Category.Meals, new DateOnly(2026, 3, 6));

        // Act and Assert:
        Assert.That(expense.Status, Is.EqualTo(ExpenseStatus.Pending));
        Assert.Throws<UnauthorizedAccessException>(() => _service.Reject(expense.Id, role));
    }


    [Test]
    public void RejectionOfNonPendingExpenseFails()
    {
        // Arrange:
        Expense expense = _service.Submit("Lunch", 11.00m, Category.Meals, new DateOnly(2026, 2, 13));
        _service.Approve(expense.Id, Role.Manager);

        // Act & Assert:
        Assert.That(expense.Status, Is.EqualTo(ExpenseStatus.Approved));
        Assert.Throws<InvalidOperationException>(() => _service.Reject(expense.Id, Role.Manager));
    }


    [Test]
    public void ApprovalOfNonPendingExpenseFails()
    {
        // Arrange:
        Expense expense = _service.Submit("Lunch", 17.22m, Category.Meals, new DateOnly(2026, 2, 1));
        _service.Reject(expense.Id, Role.Manager);

        // Act & Assert:
        Assert.That(expense.Status, Is.EqualTo(ExpenseStatus.Rejected));
        Assert.Throws<InvalidOperationException>(() => _service.Approve(expense.Id, Role.Manager));
    }


    [Test]
    public void ReimbursingApprovedOrderSucceeds()
    {
        // Arrange:
        Expense expense = _service.Submit("Lunch", 17.22m, Category.Meals, new DateOnly(2026, 2, 1));
        _service.Approve(expense.Id, Role.Manager);

        // Act:
        _service.Reimburse(expense.Id);

        // Assert:
        Assert.That(expense.Status, Is.EqualTo(ExpenseStatus.Reimbursed));
    }

    [Test]
    public void ReimbursingPendigOrderFails()
    {
        // Arrange:
        Expense expense = _service.Submit("Coffee", 20.01m, Category.Meals, new DateOnly(2026, 3, 1));

        // Act & Assert:
        Assert.That(expense.Status, Is.EqualTo(ExpenseStatus.Pending));
        Assert.Throws<InvalidOperationException>(() => _service.Reimburse(expense.Id));
    }

    [Test]
    public void ReimbursingRejectedOrderFails()
    {
        // Arrange:
        Expense expense = _service.Submit("Cake", 100.01m, Category.Meals, new DateOnly(2026, 2, 1));

        // Act:
        _service.Reject(expense.Id, Role.Manager); 
        // Assert:
        Assert.That(expense.Status, Is.EqualTo(ExpenseStatus.Rejected));
        Assert.Throws<InvalidOperationException>(() => _service.Reimburse(expense.Id));
    }


    [Test]
    public void ReimbursingReimbursedOrderFails()
    {
        // Arrange:
        Expense expense = _service.Submit("Coat", 1000.01m, Category.Travel, new DateOnly(2026, 2, 2));

        // Act:
        _service.Approve(expense.Id, Role.Manager);
        _service.Reimburse(expense.Id); 
        
        // Assert:
        Assert.That(expense.Status, Is.EqualTo(ExpenseStatus.Reimbursed));
        Assert.Throws<InvalidOperationException>(() => _service.Reimburse(expense.Id));
    }


    [Test]
    public void DeletingApprovedOrderFails()
    {
        // Arrange:
        Expense expense = _service.Submit("Latte", 21.02m, Category.Meals, new DateOnly(2026, 6, 1));

        // Act:
        Assert.That(expense.Status, Is.EqualTo(ExpenseStatus.Pending));
        _service.Approve(expense.Id, Role.Manager);

        // Assert:
        Assert.That(expense.Status, Is.EqualTo(ExpenseStatus.Approved));
        Assert.Throws<InvalidOperationException>(() => _service.Delete(expense.Id));
    }


    [Test]
    public void DeletingRejectedOrderFails()
    {
        // Arrange:
        Expense expense = _service.Submit("Latte", 21.02m, Category.Meals, new DateOnly(2026, 6, 2));

        // Act:
        Assert.That(expense.Status, Is.EqualTo(ExpenseStatus.Pending));
        _service.Reject(expense.Id, Role.Manager);

        // Assert:
        Assert.That(expense.Status, Is.EqualTo(ExpenseStatus.Rejected));
        Assert.Throws<InvalidOperationException>(() => _service.Delete(expense.Id));
    }


    [Test]
    public void DeleteReimbursedOrderSucceed()
    {
        // Arrange: 
        Expense expense = _service.Submit("Kota", 12.31m, Category.Meals, new DateOnly(2026, 1, 2));
        _service.Approve(expense.Id, Role.Manager);
        _service.Reimburse(expense.Id);
        
        // Act & Assert:
        Assert.That(expense.Status, Is.EqualTo(ExpenseStatus.Reimbursed));
        Assert.Throws<InvalidOperationException>(() => _service.Delete(expense.Id));
    }


    [Test]
    public void DeletingPendingOrderSucceeds()
    {
        // Arrange:
        Expense expense = _service.Submit("Coffee", 2.13m, Category.Meals, new DateOnly(2026, 4, 3));

        // Act:
        Assert.That(expense.Status, Is.EqualTo(ExpenseStatus.Pending));
        _service.Delete(expense.Id);


        // Assert:
        Assert.Throws<KeyNotFoundException>(() => _service.Find(expense.Id));
    }


    [Test]
    public void AnyActionOnUnknownIdFails()
    {
        // Act & Assert:
        Assert.Throws<KeyNotFoundException>(() => _service.Approve(514, Role.Manager));
        Assert.Throws<KeyNotFoundException>(() => _service.Reject(522, Role.Manager));
        Assert.Throws<KeyNotFoundException>(() => _service.Reimburse(514));
        Assert.Throws<KeyNotFoundException>(() => _service.Delete(516));

    }



























    [Test]
    public void Invalid_Description_Fails()
    {
        // Arrange:
        var date = new DateOnly(2026, 5, 3);

        // Act: and Assert:
        Assert.Throws<ArgumentException>(() => _service.Submit(null!, 10.90m, Category.Meals, date));
    }


    [Test]
    public void DescriptionWithSpacesStoredTrimmed()
    {
        // Arrange:
        string description = " Lunch ";
        DateOnly date = new DateOnly(2026, 4, 2);
        decimal amount = 11.12m;

        // Act:
        var expense = _service.Submit(description, amount, Category.Meals, date);

        // Assert:
        Assert.That(expense.Description, Is.EqualTo("Lunch"));
    }

    [Test]
    public void MinimumValidAmount()
    {
        // Arrange:
        decimal amount = 0.01m;
        DateOnly date = new DateOnly(2026, 6, 7);
        string description = "Dinner";

        // Act:
        var expense = _service.Submit(description, amount, Category.Meals, date);

        // Assert:
        Assert.That(expense.Status, Is.EqualTo(ExpenseStatus.Pending));
    }

    [Test]
    public void ZeroAndNegativeAmountSubmitionFails()
    {
       // Act & Assert:
       Assert.Throws<ArgumentOutOfRangeException>(() => _service.Submit(
        "Equipment",
        0, 
        Category.Office,
        new DateOnly(2026, 6, 3)
       ));


       Assert.Throws<ArgumentOutOfRangeException>(() => _service.Submit(
        "Equipment",
        -11.34m, 
        Category.Office,
        new DateOnly(2026, 6, 3)
       ));
    }


    [TestCase(2026, 6, 16)]
    [TestCase(2026, 7, 1)]
    [TestCase(2027, 6, 15)]
    public void FutureDatesFail(int year, int month, int day)
    {
        // Act & Assert:
        Assert.Throws<ArgumentOutOfRangeException>(() => _service.Submit(
        "Equipment",
        -11.34m, 
        Category.Office,
        new DateOnly(year, month, day)
       ));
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
