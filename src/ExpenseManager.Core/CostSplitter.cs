namespace ExpenseManager.Core;

public static class CostSplitter
{
    public static IReadOnlyList<decimal> Split(decimal amount, int people)
    {
        if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
        if (people < 1) throw new ArgumentOutOfRangeException(nameof(people));
        var share = Math.Round(amount / people, 2);
        return Enumerable.Repeat(share, people).ToList();
    }
}
