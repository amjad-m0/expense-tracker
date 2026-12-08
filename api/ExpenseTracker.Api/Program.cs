using ExpenseTracker.Api;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var conn = builder.Configuration.GetConnectionString("Default") ?? "Data Source=expenses.db";
builder.Services.AddDbContext<AppDb>(o => o.UseSqlite(conn));
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins("http://localhost:4200").AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var demo = app.Configuration.GetValue<bool>("SeedDemoData");
    await scope.ServiceProvider.GetRequiredService<AppDb>().SeedAsync(demo);
}

app.UseCors();
app.UseDefaultFiles();
app.UseStaticFiles();

var api = app.MapGroup("/api");

api.MapGet("/categories", (AppDb db) => db.Categories.OrderBy(c => c.Name).ToListAsync());

api.MapGet("/transactions", async (AppDb db, string? month, int? categoryId) =>
{
    var q = db.Transactions.Include(t => t.Category).AsQueryable();
    if (!string.IsNullOrWhiteSpace(month))
    {
        if (!TryMonth(month, out var from)) return Results.BadRequest("month must look like 2026-12");
        var to = from.AddMonths(1);
        q = q.Where(t => t.Date >= from && t.Date < to);
    }
    if (categoryId is not null) q = q.Where(t => t.CategoryId == categoryId);
    var list = await q.OrderByDescending(t => t.Date).ThenByDescending(t => t.Id).ToListAsync();
    return Results.Ok(list.Select(Dto));
});

api.MapPost("/transactions", async (AppDb db, TransactionInput input) =>
{
    var error = await Validate(db, input);
    if (error is not null) return Results.BadRequest(error);
    var t = new Transaction();
    Apply(t, input);
    db.Transactions.Add(t);
    await db.SaveChangesAsync();
    await db.Entry(t).Reference(x => x.Category).LoadAsync();
    return Results.Created($"/api/transactions/{t.Id}", Dto(t));
});

api.MapPut("/transactions/{id:int}", async (AppDb db, int id, TransactionInput input) =>
{
    var t = await db.Transactions.FindAsync(id);
    if (t is null) return Results.NotFound();
    var error = await Validate(db, input);
    if (error is not null) return Results.BadRequest(error);
    Apply(t, input);
    await db.SaveChangesAsync();
    await db.Entry(t).Reference(x => x.Category).LoadAsync();
    return Results.Ok(Dto(t));
});

api.MapDelete("/transactions/{id:int}", async (AppDb db, int id) =>
{
    var t = await db.Transactions.FindAsync(id);
    if (t is null) return Results.NotFound();
    db.Transactions.Remove(t);
    await db.SaveChangesAsync();
    return Results.NoContent();
});

api.MapGet("/summary", async (AppDb db, string? month) =>
{
    var key = month ?? DateTime.Today.ToString("yyyy-MM");
    if (!TryMonth(key, out var from)) return Results.BadRequest("month must look like 2026-12");
    var to = from.AddMonths(1);
    var rows = await db.Transactions.Include(t => t.Category)
        .Where(t => t.Date >= from && t.Date < to).ToListAsync();
    var income = rows.Where(t => t.Type == TxType.Income).Sum(t => t.Amount);
    var expenses = rows.Where(t => t.Type == TxType.Expense).Sum(t => t.Amount);
    var byCat = rows.Where(t => t.Type == TxType.Expense)
        .GroupBy(t => t.Category!)
        .Select(g => new CategoryTotal(g.Key.Id, g.Key.Name, g.Sum(t => t.Amount)))
        .OrderByDescending(c => c.Total).ToList();
    return Results.Ok(new Summary(key, income, expenses, income - expenses, byCat));
});

app.MapFallbackToFile("index.html");
app.Run();

static bool TryMonth(string s, out DateOnly first) =>
    DateOnly.TryParseExact(s + "-01", "yyyy-MM-dd", out first);

static async Task<string?> Validate(AppDb db, TransactionInput i)
{
    if (string.IsNullOrWhiteSpace(i.Description)) return "Description is required.";
    if (i.Description.Length > 120) return "Description is too long (max 120).";
    if (i.Amount <= 0) return "Amount must be greater than zero.";
    if (!await db.Categories.AnyAsync(c => c.Id == i.CategoryId)) return "Unknown category.";
    return null;
}

static void Apply(Transaction t, TransactionInput i)
{
    t.Description = i.Description!.Trim();
    t.Amount = Math.Round(i.Amount, 2);
    t.Date = i.Date;
    t.Type = i.Type;
    t.CategoryId = i.CategoryId;
}

static object Dto(Transaction t) => new
{
    t.Id, t.Description, t.Amount, t.Date,
    Type = t.Type.ToString(), t.CategoryId, Category = t.Category?.Name
};

public partial class Program;
