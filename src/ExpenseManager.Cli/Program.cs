using System.Globalization;
using ExpenseManager.Core;

var repository = new JsonExpenseRepository("expenses.json");
var expenses = new ExpenseService(repository, new SystemClock());
var reports = new ReportService(repository);

string Ask(string prompt)
{
    Console.Write($"{prompt}: ");
    return Console.ReadLine() ?? "";
}
int AskInt(string prompt) => int.Parse(Ask(prompt));
decimal AskMoney(string prompt) => decimal.Parse(Ask(prompt), CultureInfo.InvariantCulture);
T AskEnum<T>(string prompt) where T : struct, Enum =>
    Enum.Parse<T>(Ask($"{prompt} ({string.Join("/", Enum.GetNames<T>())})"), true);

while (true)
{
    Console.WriteLine("\n1 Add  2 List  3 Approve  4 Reject  5 Reimburse  6 Delete  7 Report  8 Budget  9 Export  10 Split  0 Exit");
    var choice = Ask("Choice");
    if (choice == "0") break;
    try
    {
        switch (choice)
        {
            case "1":
                var added = expenses.Submit(Ask("Description"), AskMoney("Amount"),
                    AskEnum<Category>("Category"),
                    DateOnly.ParseExact(Ask("Date yyyy-MM-dd"), "yyyy-MM-dd", CultureInfo.InvariantCulture));
                Console.WriteLine($"Added #{added.Id}");
                break;
            case "2":
                foreach (var e in repository.GetAll())
                    Console.WriteLine($"#{e.Id} {e.Date:yyyy-MM-dd} {e.Category} R{e.Amount:F2} {e.Status} {e.Description}");
                break;
            case "3": expenses.Approve(AskInt("Id"), AskEnum<Role>("Role")); break;
            case "4": expenses.Reject(AskInt("Id"), AskEnum<Role>("Role")); break;
            case "5": expenses.Reimburse(AskInt("Id")); break;
            case "6": expenses.Delete(AskInt("Id")); break;
            case "7":
                var (y, m) = (AskInt("Year"), AskInt("Month"));
                Console.WriteLine($"Total R{reports.MonthlyTotal(y, m):F2}, average R{reports.MonthlyAverage(y, m):F2}");
                foreach (var t in reports.TotalsByCategory(y, m)) Console.WriteLine($"  {t.Category}: R{t.Total:F2}");
                break;
            case "8":
                Console.WriteLine(reports.CheckBudget(AskEnum<Category>("Category"), AskMoney("Limit"), AskInt("Year"), AskInt("Month")));
                break;
            case "9":
                File.WriteAllText("expenses.csv", reports.ExportCsv());
                Console.WriteLine("Saved expenses.csv");
                break;
            case "10":
                Console.WriteLine(string.Join(", ", CostSplitter.Split(AskMoney("Amount"), AskInt("People"))));
                break;
        }
    }
    catch (Exception ex) { Console.WriteLine($"Error: {ex.Message}"); }
}
