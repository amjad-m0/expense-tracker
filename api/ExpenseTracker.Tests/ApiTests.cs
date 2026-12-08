using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace ExpenseTracker.Tests;

public class ApiTests : IClassFixture<ApiTests.Factory>
{
    public class Factory : WebApplicationFactory<Program>
    {
        private readonly string _file = Path.Combine(Path.GetTempPath(), $"et-{Guid.NewGuid():N}.db");
        protected override void ConfigureWebHost(IWebHostBuilder builder) =>
            builder.UseSetting("ConnectionStrings:Default", $"Data Source={_file}");
    }

    private readonly HttpClient _http;
    public ApiTests(Factory f) => _http = f.CreateClient();

    private static object Body(string desc, decimal amount, string type, int cat, string date = "2026-03-10") =>
        new { description = desc, amount, date, type = type == "Income" ? 1 : 0, categoryId = cat };

    [Fact]
    public async Task Categories_are_seeded()
    {
        var cats = await _http.GetFromJsonAsync<JsonElement>("/api/categories");
        Assert.True(cats.GetArrayLength() >= 8);
    }

    [Fact]
    public async Task Create_then_list_and_delete()
    {
        var res = await _http.PostAsJsonAsync("/api/transactions", Body("Coffee beans", 12.5m, "Expense", 2));
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var created = await res.Content.ReadFromJsonAsync<JsonElement>();
        var id = created.GetProperty("id").GetInt32();

        var list = await _http.GetFromJsonAsync<JsonElement>("/api/transactions?month=2026-03");
        Assert.Contains(list.EnumerateArray(), t => t.GetProperty("id").GetInt32() == id);

        Assert.Equal(HttpStatusCode.NoContent, (await _http.DeleteAsync($"/api/transactions/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _http.DeleteAsync($"/api/transactions/{id}")).StatusCode);
    }

    [Theory]
    [InlineData("", 10, 2)]
    [InlineData("Valid", 0, 2)]
    [InlineData("Valid", -5, 2)]
    [InlineData("Valid", 10, 9999)]
    public async Task Invalid_input_is_rejected(string desc, decimal amount, int cat)
    {
        var res = await _http.PostAsJsonAsync("/api/transactions", Body(desc, amount, "Expense", cat));
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task Summary_adds_up_income_and_expenses()
    {
        await _http.PostAsJsonAsync("/api/transactions", Body("Pay", 1000, "Income", 1, "2026-05-01"));
        await _http.PostAsJsonAsync("/api/transactions", Body("Rent", 400, "Expense", 4, "2026-05-02"));
        await _http.PostAsJsonAsync("/api/transactions", Body("Food", 100.25m, "Expense", 2, "2026-05-03"));

        var s = await _http.GetFromJsonAsync<JsonElement>("/api/summary?month=2026-05");
        Assert.Equal(1000m, s.GetProperty("income").GetDecimal());
        Assert.Equal(500.25m, s.GetProperty("expenses").GetDecimal());
        Assert.Equal(499.75m, s.GetProperty("balance").GetDecimal());
        Assert.Equal(2, s.GetProperty("byCategory").GetArrayLength());
    }

    [Fact]
    public async Task Bad_month_returns_400()
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await _http.GetAsync("/api/summary?month=nope")).StatusCode);
    }
}
