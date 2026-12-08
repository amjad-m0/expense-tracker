# Expense Tracker

A small full-stack app for tracking income and spending by month. It is a practice project: an ASP.NET Core 8 Web API with SQLite on the back end and an Angular 19 single-page app on the front end.

It is not used by any company or client. The sample data you can switch on is fake.

## What it does

- Add income and expense transactions with a description, amount, date and category
- See income, expenses and balance for any month
- See spending by category as bars
- Filter the transaction list by category and delete entries
- Server-side validation (empty description, amount of zero or less, unknown category) with clear error messages in the UI

## Stack

| Part | Tech |
| --- | --- |
| API | ASP.NET Core 8 minimal APIs, Entity Framework Core 8, SQLite |
| Tests | xUnit with `WebApplicationFactory` (runs the real API against a temporary SQLite file) |
| Web | Angular 19, standalone components, signals, `HttpClient` |
| CI | GitHub Actions: `dotnet test` and `ng build` |

## Run it

You need the .NET 8 SDK and Node 20 or newer.

Build the Angular app into the API's `wwwroot`, then start the API. One process serves both.

```bash
cd web
npm install
npx ng build

cd ../api/ExpenseTracker.Api
SeedDemoData=true ASPNETCORE_URLS=http://localhost:5080 dotnet run
```

Open http://localhost:5080. `SeedDemoData=true` adds ten made-up transactions for the current month. Leave it out to start empty.

### Develop with live reload

```bash
# terminal 1
cd api/ExpenseTracker.Api
ASPNETCORE_URLS=http://localhost:5080 dotnet run

# terminal 2
cd web
npm install
npx ng serve   # http://localhost:4200, /api is proxied to port 5080
```

### Tests

```bash
dotnet test api/ExpenseTracker.sln
```

## API

| Method | Route | Notes |
| --- | --- | --- |
| GET | `/api/categories` | Seeded on first run |
| GET | `/api/transactions?month=2026-12&categoryId=2` | Both filters optional |
| POST | `/api/transactions` | Body: `description`, `amount`, `date`, `type` (0 expense, 1 income), `categoryId` |
| PUT | `/api/transactions/{id}` | Same body as POST |
| DELETE | `/api/transactions/{id}` | 204 on success |
| GET | `/api/summary?month=2026-12` | Income, expenses, balance and totals per category |

## Layout

```
api/ExpenseTracker.Api     Minimal API, EF Core model, seeding
api/ExpenseTracker.Tests   Integration tests
web/                       Angular app
```

## Possible next steps

- Edit existing transactions in the UI (the PUT endpoint already exists)
- Login and per-user data
- Monthly budgets per category
