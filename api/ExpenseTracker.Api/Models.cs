using System.ComponentModel.DataAnnotations;

namespace ExpenseTracker.Api;

public enum TxType { Expense = 0, Income = 1 }

public class Category
{
    public int Id { get; set; }
    [Required, MaxLength(40)] public string Name { get; set; } = "";
}

public class Transaction
{
    public int Id { get; set; }
    [Required, MaxLength(120)] public string Description { get; set; } = "";
    public decimal Amount { get; set; }
    public DateOnly Date { get; set; }
    public TxType Type { get; set; }
    public int CategoryId { get; set; }
    public Category? Category { get; set; }
}

public record TransactionInput(string? Description, decimal Amount, DateOnly Date, TxType Type, int CategoryId);

public record CategoryTotal(int CategoryId, string Category, decimal Total);

public record Summary(string Month, decimal Income, decimal Expenses, decimal Balance, List<CategoryTotal> ByCategory);
