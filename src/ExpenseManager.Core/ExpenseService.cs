namespace ExpenseManager.Core;

public class ExpenseService
{
    private const decimal ManagerThreshold = 5000.00m;
    private readonly IExpenseRepository _repository;
    private readonly IClock _clock;

    public ExpenseService(IExpenseRepository repository, IClock clock)
    {
        _repository = repository;
        _clock = clock;
    }

    public Expense Submit(string description, decimal amount, Category category, DateOnly date)
    {
        if (string.IsNullOrWhiteSpace(description))
            throw new ArgumentException("Description is required.", nameof(description));
        description = description.Trim();
        if (description.Length > 100)
            throw new ArgumentException("Description is too long.", nameof(description));
        if (amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(amount), "Amount must be positive.");
        if (date > _clock.Today)
            throw new ArgumentOutOfRangeException(nameof(date), "Date cannot be in the future.");

        return _repository.Add(new Expense
        {
            Description = description,
            Amount = amount,
            Category = category,
            Date = date
        });
    }

    public void Approve(int id, Role approver)
    {
        var expense = Find(id);
        if (expense.Status != ExpenseStatus.Pending)
            throw new InvalidOperationException("Only pending expenses can be approved.");
        if (approver == Role.Employee)
            throw new UnauthorizedAccessException("Employees cannot approve expenses.");
        if (expense.Amount > ManagerThreshold && approver != Role.Manager)
            throw new UnauthorizedAccessException("A manager must approve this expense.");
        SetStatus(expense, ExpenseStatus.Approved);
    }

    public void Reject(int id, Role approver)
    {
        var expense = Find(id);
        if (expense.Status != ExpenseStatus.Pending)
            throw new InvalidOperationException("Only pending expenses can be rejected.");
        if (approver == Role.Employee)
            throw new UnauthorizedAccessException("Employees cannot reject expenses.");
        SetStatus(expense, ExpenseStatus.Rejected);
    }

    public void Reimburse(int id)
    {
        var expense = Find(id);
        if (expense.Status is ExpenseStatus.Rejected or ExpenseStatus.Reimbursed or ExpenseStatus.Pending)
            throw new InvalidOperationException("Only approved expenses can be reimbursed.");
        SetStatus(expense, ExpenseStatus.Reimbursed);
    }

    public void Delete(int id)
    {
        var expense = Find(id);
        if (expense.Status != ExpenseStatus.Pending)
            throw new InvalidOperationException("Only pending expenses can be deleted.");
        _repository.Delete(id);
    }

    public Expense Find(int id) =>
        _repository.GetById(id) ?? throw new KeyNotFoundException($"Expense {id} not found.");

    private void SetStatus(Expense expense, ExpenseStatus status)
    {
        expense.Status = status;
        _repository.Update(expense);
    }
}
