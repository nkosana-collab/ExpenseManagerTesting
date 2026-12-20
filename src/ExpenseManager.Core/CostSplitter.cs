using System.Reflection.Metadata.Ecma335;

namespace ExpenseManager.Core;

public static class CostSplitter
{
    public static IReadOnlyList<decimal> Split(decimal amount, int people)
    {
        if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
        if (people < 1) throw new ArgumentOutOfRangeException(nameof(people));

        // for equal share split:
        if (amount == Math.Round(amount / people, 2)* people)
        {
            var share = Math.Round(amount / people, 2);
            return Enumerable.Repeat(share, people).ToList();
        }
        
        // for unequal share split:
        decimal remainingBalance = amount - (Math.Round(amount / people, 2) * people);
        List<decimal> OddShares = new List<decimal>();

        for (int i = 0; i < people; i++)
        {
            if(remainingBalance > 0)
            {
                OddShares.Add(Math.Round(amount / people, 2) + 0.01m);
                remainingBalance -= 0.01m;
            }
            else
            {
                OddShares.Add(Math.Round(amount / people, 2));
            }
        }

        return OddShares;
    }
}
