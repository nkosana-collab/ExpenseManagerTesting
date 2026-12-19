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
    public void SpecifYearExpenseReapotCountsThatYearOnly()
    {
        // Arrange: 
        Expense expense2025 = _service.Submit("Uniform", 100.00m, Category.Office, new DateOnly(2025, 6, 1));
        Expense expense2026_1 = _service.Submit("Painting", 250.10m, Category.Training, new DateOnly(2026, 6, 13));
        Expense expense2026_2 = _service.Submit("Agency", 50.00m, Category.Travel, new DateOnly(2026, 6, 11));

        InMemoryExpenseRepository  inMemoryExpenseRepository = new InMemoryExpenseRepository();
        inMemoryExpenseRepository.Add(expense2025);
        inMemoryExpenseRepository.Add(expense2026_1);
        inMemoryExpenseRepository.Add(expense2026_2);

        ReportService reportService = new ReportService(inMemoryExpenseRepository);

        // Act:
        var Total = reportService.MonthlyTotal(2026, 6);

        // Assert:
        Assert.That(Total, Is.EqualTo(300.10m));
        Assert.That(reportService.MonthlyTotal(2025, 6), Is.EqualTo(100.00m));
    }


    [Test]
    public void RejectedExpenseNotCountedInMonthlyTotal()
    {
        // Arrange:
        Expense expense1 = _service.Submit("Conflakes", 35.99m, Category.Meals, new DateOnly(2026, 6, 10));
        Expense expense2 = _service.Submit("Pap", 50.00m, Category.Meals, new DateOnly(2026, 6, 2));

        _service.Reject(expense1.Id, Role.Manager);

        InMemoryExpenseRepository inMemoryExpenseRepository = new InMemoryExpenseRepository();
        inMemoryExpenseRepository.Add(expense1);
        inMemoryExpenseRepository.Add(expense2);

        ReportService reportService = new ReportService(inMemoryExpenseRepository);

        // Act:
        var Total = reportService.MonthlyTotal(2026, 6);

        // Assert:
        Assert.That(Total, Is.EqualTo(50.00m));
    }


    [Test]
    public void AverageMidpointsRoundAwayFromZero()
    {
        // Arrange:
        Expense expense1 = _service.Submit("Shoes", 10.00m, Category.Training, new DateOnly(2026, 5, 2));
        Expense expense2 = _service.Submit("Screens", 10.01m, Category.Office, new DateOnly(2026, 5, 5));

        InMemoryExpenseRepository inMemoryExpenseRepository = new InMemoryExpenseRepository();
        inMemoryExpenseRepository.Add(expense1);
        inMemoryExpenseRepository.Add(expense2);

        ReportService reportService = new ReportService(inMemoryExpenseRepository);

        // Act:
        var Average = reportService.MonthlyAverage(2026, 5);

        // Assert:
        Assert.That(Average, Is.EqualTo(10.01m));
    }


    [Test]
    public void NoExpenseInMonthTotalZero()
    {
        // Arrange:
        Expense expense = _service.Submit("Life", 27000.99m, Category.Software, new DateOnly(2026, 2, 5));
        InMemoryExpenseRepository inMemoryExpenseRepository = new InMemoryExpenseRepository();
        ReportService reportService = new ReportService(inMemoryExpenseRepository);

        // Act:
        var Total = reportService.MonthlyTotal(2026, 3);

        // Assert:
        Assert.That(Total, Is.EqualTo(0));
    }

    [Test]
    public void NoExpenseInMonthAveragesZero()
    {
        // Arrange:
        Expense expense = _service.Submit("Chaser", 33.02m, Category.Software, new DateOnly(2025, 7, 23));
        InMemoryExpenseRepository inMemoryExpenseRepository = new InMemoryExpenseRepository();
        ReportService reportService = new ReportService(inMemoryExpenseRepository);

        // Act:
        var Average = reportService.MonthlyAverage(2025, 4);

        // Assert
        Assert.That(Average, Is.EqualTo(0));
    }


    [Test]
    public void NoExpenseReturnsEmptyCategoryList()
    {
        // Arrange:
        Expense expense = _service.Submit("Cups", 150.00m, Category.Meals, new DateOnly(2026, 4, 7));
        InMemoryExpenseRepository inMemoryExpenseRepository = new InMemoryExpenseRepository();
        ReportService reportService = new ReportService(inMemoryExpenseRepository);

        // Act:
        var CategoryList = reportService.TotalsByCategory(2026, 6);

        // Assert:
        Assert.That(CategoryList, Is.Empty);
    }


    [Test]
    public void HighestCategoryTotalListedFirst()
    {
        // Arrange:
        Expense expense1 = _service.Submit("Golf Ball", 205.01m, Category.Software, new DateOnly(2026, 2, 3));
        Expense expense2 = _service.Submit("Jacket", 150.99m, Category.Office, new DateOnly(2026, 2, 18));
        Expense expense3 = _service.Submit("Lunch", 29.99m, Category.Meals, new DateOnly(2026, 2, 1));

        InMemoryExpenseRepository inMemoryExpenseRepository = new InMemoryExpenseRepository();
        inMemoryExpenseRepository.Add(expense2);
        inMemoryExpenseRepository.Add(expense1);
        inMemoryExpenseRepository.Add(expense3);

        ReportService reportService = new ReportService(inMemoryExpenseRepository);

        // Act:
        var CategoryList = reportService.TotalsByCategory(2026, 2);
        CategoryTotal categoryTotal = CategoryList[0];

        // Assert:
        Assert.That(categoryTotal.Category, Is.EqualTo(Category.Software));
        Assert.That(categoryTotal.Total, Is.EqualTo(205.01m));
    }

    [Test]
    public void SpendingBelow80PercentOfLimitIsOk()
    {
        // Arrange:
        Expense expense = _service.Submit("Grocery", 67.22m, Category.Meals, new DateOnly(2026, 4, 1));
        InMemoryExpenseRepository inMemoryExpenseRepository = new InMemoryExpenseRepository();
        inMemoryExpenseRepository.Add(expense);

        ReportService reportService = new ReportService(inMemoryExpenseRepository);

        // Act:
        var Status = reportService.CheckBudget(Category.Meals, 100.00m, 2026, 4);

        // Assert:
        Assert.That(Status, Is.EqualTo(BudgetStatus.Ok));
    }

    [Test]
    public void Spending80To100PercentOfLimitsReturnsWarning()
    {
        // Arrange:
        Expense expense = _service.Submit("Milk", 200.00m, Category.Meals, new DateOnly(2026, 2, 14));
        InMemoryExpenseRepository inMemoryExpenseRepository = new InMemoryExpenseRepository();
        inMemoryExpenseRepository.Add(expense);

        ReportService reportService = new ReportService(inMemoryExpenseRepository);

        // Act:
        var Status1 = reportService.CheckBudget(Category.Meals, 250.00m, 2026, 2);
        var Status2 = reportService.CheckBudget(Category.Meals, 225.99m, 2026, 2);
        var Status3 = reportService.CheckBudget(Category.Meals, 200.00m, 2026, 2);

        // Assert:
        Assert.That(Status1, Is.EqualTo(BudgetStatus.Warning));
        Assert.That(Status2, Is.EqualTo(BudgetStatus.Warning));
        Assert.That(Status3, Is.EqualTo(BudgetStatus.Warning));
    }


    [Test]
    public void SpendingAbove100PercentExceedsLimity()
    {
        // Arrange:
        Expense expense = _service.Submit("Blankets", 451.00m, Category.Software, new DateOnly(2025, 12, 10));
        InMemoryExpenseRepository inMemoryExpenseRepository = new InMemoryExpenseRepository();
        inMemoryExpenseRepository.Add(expense);

        ReportService reportService = new ReportService(inMemoryExpenseRepository);

        // Act:
        var Status = reportService.CheckBudget(Category.Software, 450.00m, 2025, 12);

        // Assert:
        Assert.That(Status, Is.EqualTo(BudgetStatus.Exceeded));
    }


    [Test]
    public void LimitOfZeroAndBelowIsRejected()
    {
        // Arrange:
        Expense expense = _service.Submit("Cheese", 300.88m, Category.Meals, new DateOnly(2025, 3, 18));
        InMemoryExpenseRepository inMemoryExpenseRepository = new InMemoryExpenseRepository();
        inMemoryExpenseRepository.Add(expense);

        ReportService reportService = new ReportService(inMemoryExpenseRepository);

        // Act & Assert:
        Assert.Throws<ArgumentOutOfRangeException>(() => reportService.CheckBudget(Category.Meals, 0, 2025, 3));
        Assert.Throws<ArgumentOutOfRangeException>(() => reportService.CheckBudget(Category.Meals, -0.01m, 2025, 3)); 
    }





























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
