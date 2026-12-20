using System.Globalization;
using System.Text;

namespace ExpenseManager.Core;

public class ReportService
{
    private readonly IExpenseRepository _repository;

    public ReportService(IExpenseRepository repository) => _repository = repository;

    private IEnumerable<Expense> Counted() =>
        _repository.GetAll().Where(e => e.Status != ExpenseStatus.Rejected);

    private IEnumerable<Expense> InMonth(int year, int month) =>
        Counted().Where(e => e.Date.Month == month && e.Date.Year == year);

    public decimal MonthlyTotal(int year, int month) => InMonth(year, month).Sum(e => e.Amount);

    public decimal MonthlyAverage(int year, int month)
    {
        var items = InMonth(year, month).ToList();
        return items.Count == 0 ? 0m : Math.Round(items.Average(e => e.Amount), 2, MidpointRounding.ToPositiveInfinity);
    }

    public IReadOnlyList<CategoryTotal> TotalsByCategory(int year, int month) =>
        InMonth(year, month)
            .GroupBy(e => e.Category)
            .Select(g => new CategoryTotal(g.Key, g.Sum(e => e.Amount)))
            .OrderByDescending(t => t.Total)
            .ToList();

    public BudgetStatus CheckBudget(Category category, decimal limit, int year, int month)
    {
        if (limit <= 0) throw new ArgumentOutOfRangeException(nameof(limit));
        var spent = InMonth(year, month).Where(e => e.Category == category).Sum(e => e.Amount);
        if (spent > limit) return BudgetStatus.Exceeded;
        return spent >= limit * 0.8m ? BudgetStatus.Warning : BudgetStatus.Ok;
    }

    public string ExportCsv()
    {
        var csv = new StringBuilder("Id,Date,Category,Description,Amount,Status\n");
        foreach (var e in _repository.GetAll().OrderBy(e => e.Id))
        {
            csv.Append(string.Join(",",
                e.Id,
                e.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                e.Category,
                Escape(e.Description),
                e.Amount.ToString("F2", CultureInfo.InvariantCulture),
                e.Status));
            csv.Append('\n');
        }
        return csv.ToString();
    }

    private static string Escape(string value) =>
        value.IndexOfAny(new[] { ',', '"', '\n' }) >= 0 ? $"\"{value}\"" : value;
}
