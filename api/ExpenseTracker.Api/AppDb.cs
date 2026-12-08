using Microsoft.EntityFrameworkCore;

namespace ExpenseTracker.Api;

public class AppDb(DbContextOptions<AppDb> options) : DbContext(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Transaction> Transactions => Set<Transaction>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Transaction>().Property(t => t.Amount).HasPrecision(12, 2);
        b.Entity<Category>().HasIndex(c => c.Name).IsUnique();
    }

    public static readonly string[] DefaultCategories =
        ["Salary", "Food", "Transport", "Bills", "Shopping", "Health", "Fun", "Other"];

    public async Task SeedAsync(bool demo)
    {
        await Database.EnsureCreatedAsync();
        if (!await Categories.AnyAsync())
        {
            Categories.AddRange(DefaultCategories.Select(n => new Category { Name = n }));
            await SaveChangesAsync();
        }
        // Sample rows are only for trying the app out. They are fake.
        if (demo && !await Transactions.AnyAsync())
        {
            int Id(string n) => Categories.First(c => c.Name == n).Id;
            var today = DateOnly.FromDateTime(DateTime.Today);
            var m = new DateOnly(today.Year, today.Month, 1);
            Transactions.AddRange(
                new Transaction { Description = "Monthly salary", Amount = 4200, Date = m, Type = TxType.Income, CategoryId = Id("Salary") },
                new Transaction { Description = "Groceries", Amount = 86.40m, Date = m.AddDays(2), Type = TxType.Expense, CategoryId = Id("Food") },
                new Transaction { Description = "Fuel", Amount = 45, Date = m.AddDays(3), Type = TxType.Expense, CategoryId = Id("Transport") },
                new Transaction { Description = "Internet bill", Amount = 39.99m, Date = m.AddDays(4), Type = TxType.Expense, CategoryId = Id("Bills") },
                new Transaction { Description = "Lunch with friends", Amount = 32.5m, Date = m.AddDays(5), Type = TxType.Expense, CategoryId = Id("Food") },
                new Transaction { Description = "New headphones", Amount = 79, Date = m.AddDays(6), Type = TxType.Expense, CategoryId = Id("Shopping") },
                new Transaction { Description = "Pharmacy", Amount = 18.75m, Date = m.AddDays(7), Type = TxType.Expense, CategoryId = Id("Health") },
                new Transaction { Description = "Cinema", Amount = 22, Date = m.AddDays(8), Type = TxType.Expense, CategoryId = Id("Fun") },
                new Transaction { Description = "Freelance side job", Amount = 350, Date = m.AddDays(9), Type = TxType.Income, CategoryId = Id("Other") },
                new Transaction { Description = "Groceries", Amount = 64.2m, Date = m.AddDays(10), Type = TxType.Expense, CategoryId = Id("Food") });
            await SaveChangesAsync();
        }
    }
}
