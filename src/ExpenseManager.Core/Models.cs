namespace ExpenseManager.Core;

public enum Category { Travel, Meals, Office, Software, Training }
public enum ExpenseStatus { Pending, Approved, Rejected, Reimbursed }
public enum Role { Employee, TeamLead, Manager }
public enum BudgetStatus { Ok, Warning, Exceeded }

public class Expense
{
    public int Id { get; set; }
    public string Description { get; set; } = "";
    public decimal Amount { get; set; }
    public Category Category { get; set; }
    public DateOnly Date { get; set; }
    public ExpenseStatus Status { get; set; } = ExpenseStatus.Pending;
}

public record CategoryTotal(Category Category, decimal Total);

public interface IClock { DateOnly Today { get; } }

public class SystemClock : IClock
{
    public DateOnly Today => DateOnly.FromDateTime(DateTime.Now);
}
