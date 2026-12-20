using System.Text.Json;

namespace ExpenseManager.Core;

public interface IExpenseRepository
{
    Expense Add(Expense expense);
    Expense? GetById(int id);
    IReadOnlyList<Expense> GetAll();
    void Update(Expense expense);
    bool Delete(int id);
}

public class InMemoryExpenseRepository : IExpenseRepository
{
    protected List<Expense> Items = new();
    private int NextId {get; set;} = 1;

    public virtual Expense Add(Expense expense)
    {
        expense.Id = NextId;
        NextId += 1;
        Items.Add(expense);
        return expense;
    }

    public Expense? GetById(int id) => Items.FirstOrDefault(e => e.Id == id);

    public IReadOnlyList<Expense> GetAll() => Items.ToList();

    public virtual void Update(Expense expense)
    {
        var index = Items.FindIndex(e => e.Id == expense.Id);
        if (index < 0) throw new KeyNotFoundException($"Expense {expense.Id} not found.");
        Items[index] = expense;
    }

    public virtual bool Delete(int id) => Items.RemoveAll(e => e.Id == id) > 0;
}

public class JsonExpenseRepository : InMemoryExpenseRepository
{
    private readonly string _path;

    public JsonExpenseRepository(string path)
    {
        _path = path;
        if (File.Exists(path))
            Items = JsonSerializer.Deserialize<List<Expense>>(File.ReadAllText(path)) ?? new();
    }

    public override Expense Add(Expense expense)
    {
        var added = base.Add(expense);
        Save();
        return added;
    }

    public override void Update(Expense expense)
    {
        base.Update(expense);
        Save();
    }

    public override bool Delete(int id)
    {
        var deleted = base.Delete(id);
        if (deleted) Save();
        return deleted;
    }

    private void Save() => File.WriteAllText(_path, JsonSerializer.Serialize(Items));
}
