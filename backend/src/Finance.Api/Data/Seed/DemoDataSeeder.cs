using Dapper;
using Finance.Api.BackgroundJobs;
using Finance.Api.Common;
using Finance.Api.Domain;
using Finance.Api.Entities;
using Finance.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Finance.Api.Data.Seed;

public sealed class DemoSettings
{
    public const string Section = "Seed";

    /// <summary>Creates the demo account with half a year of data on start-up (only if it does not exist yet).</summary>
    public bool Demo { get; set; }
    public string DemoEmail { get; set; } = "demo@finance.local";
    public string DemoPassword { get; set; } = "Demo1234";
}

/// <summary>
/// Demo account: four accounts in two currencies, six months of everyday operations, recurring payments
/// (booked by the real recurring processor), budgets and fallback exchange rates. Deterministic (fixed seed),
/// relative to today, idempotent (does nothing if the demo user exists).
/// </summary>
public sealed class DemoDataSeeder(
    AppDbContext db,
    IPasswordHasher<User> hasher,
    RecurringTransactionProcessor recurring,
    TimeProvider time,
    ILogger<DemoDataSeeder> logger)
{
    private const int Months = 6;
    private const decimal CashWithdrawal = 2_000m;
    private readonly Random _random = new(2026);

    public async Task SeedAsync(DemoSettings settings, CancellationToken ct)
    {
        var email = settings.DemoEmail.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(u => u.Email == email, ct))
            return;

        var today = TimeZones.Today(time, "Europe/Kyiv");
        var start = new DateOnly(today.Year, today.Month, 1).AddMonths(-(Months - 1));
        await SeedRatesAsync(start, today, ct);

        var now = time.GetUtcNow();
        var user = new User
        {
            Id = Guid.CreateVersion7(),
            Email = email,
            CreatedAt = now,
            Settings = new UserSettings { BaseCurrency = "UAH", TimeZone = "Europe/Kyiv" },
        };
        user.PasswordHash = hasher.HashPassword(user, settings.DemoPassword);
        var categories = DefaultCategories.For(user.Id).ToList();
        Category Cat(string name) => categories.Single(c => c.Name == name);

        Account NewAccount(string name, AccountType type, string currency, decimal initial) => new()
        {
            Id = Guid.CreateVersion7(),
            UserId = user.Id,
            Name = name,
            Type = type,
            Currency = currency,
            InitialBalance = initial,
            CreatedAt = now,
        };
        var card = NewAccount("Monobank", AccountType.DebitCard, "UAH", 18_000m);
        var cash = NewAccount("Готівка", AccountType.Cash, "UAH", 3_000m);
        var credit = NewAccount("Кредитка", AccountType.CreditCard, "UAH", 0m);
        var savings = NewAccount("Заощадження", AccountType.Savings, "USD", 1_500m);

        db.Users.Add(user);
        db.Categories.AddRange(categories);
        db.Accounts.AddRange(card, cash, credit, savings);

        var transactions = new List<Transaction>();
        void Add(TransactionType type, Account account, decimal amount, DateOnly date, Category? category, string? description,
            Account? to = null, decimal? toAmount = null)
        {
            if (date > today)
                return;
            transactions.Add(new Transaction
            {
                Id = Guid.CreateVersion7(),
                UserId = user.Id,
                Type = type,
                AccountId = account.Id,
                ToAccountId = to?.Id,
                CategoryId = category?.Id,
                Amount = amount,
                ToAmount = toAmount,
                Date = date,
                Description = description,
                CreatedAt = now,
            });
        }

        // Cash is spent only while it covers the purchase, and topped up from the card once a month,
        // so the demo never shows a negative cash balance (cash cannot go below zero in real life).
        var cashBalance = cash.InitialBalance;
        for (var month = start; month <= today; month = month.AddMonths(1))
        {
            var days = DateTime.DaysInMonth(month.Year, month.Month);
            DateOnly Day(int d) => month.AddDays(Math.Min(d, days) - 1);
            DateOnly AnyDay() => Day(_random.Next(1, days + 1));

            Add(TransactionType.Transfer, card, CashWithdrawal, Day(1), null, "Зняття готівки", cash, CashWithdrawal);
            cashBalance += CashWithdrawal;

            // Days only grow inside this loop, so the running cash balance follows the real order of operations.
            for (var d = 1 + _random.Next(3); d <= days; d += 2 + _random.Next(3))
            {
                var amount = Amount(250, 1_900);
                var payWithCash = _random.Next(5) == 0 && cashBalance >= amount;
                if (payWithCash && Day(d) <= today)
                    cashBalance -= amount;
                Add(TransactionType.Expense, payWithCash ? cash : card, amount, Day(d), Cat("Продукти"), Pick("Сільпо", "АТБ", "Novus", "Фора", "Ринок"));
            }
            for (var i = 0; i < 5 + _random.Next(4); i++)
                Add(TransactionType.Expense, card, Amount(110, 700), AnyDay(), Cat("Кафе та ресторани"), Pick("Aroma Kava", "Пузата Хата", "Львівські круасани", "Суші-бар", "Піцерія"));
            for (var i = 0; i < 6 + _random.Next(5); i++)
                Add(TransactionType.Expense, card, Amount(40, 380), AnyDay(), Cat("Транспорт"), Pick("Uklon", "Bolt", "Метро", "АЗС WOG"));
            for (var i = 0; i < 1 + _random.Next(3); i++)
                Add(TransactionType.Expense, credit, Amount(250, 1_100), AnyDay(), Cat("Розваги"), Pick("Кіно", "Концерт", "Steam", "Боулінг"));
            for (var i = 0; i < _random.Next(3); i++)
                Add(TransactionType.Expense, card, Amount(150, 1_400), AnyDay(), Cat("Здоров'я"), Pick("Аптека", "Стоматолог", "Аналізи"));
            if (_random.Next(2) == 0)
                Add(TransactionType.Expense, credit, Amount(900, 3_800), AnyDay(), Cat("Одяг"), Pick("Zara", "Answear", "Intertop"));
            Add(TransactionType.Expense, card, Amount(1_900, 3_600), Day(15), Cat("Комунальні послуги"), "Комуналка");
            if (month.Month % 2 == 1)
                Add(TransactionType.Income, savings, Amount(350, 750), Day(20), Cat("Фриланс"), "Upwork");

            // Buying dollars and paying off the credit card: transfers, which never count as income or expense.
            var usdRate = SeedRate("USD", Day(25), start, today);
            Add(TransactionType.Transfer, card, 6_000m, Day(25), null, "Купівля валюти", savings, Math.Round(6_000m / usdRate, 2));
            Add(TransactionType.Transfer, card, 2_500m, Day(27), null, "Погашення кредитки", credit, 2_500m);
        }
        db.Transactions.AddRange(transactions);

        RecurringTemplate Template(TransactionType type, Account account, Category category, decimal amount, string description, int day) => new()
        {
            Id = Guid.CreateVersion7(),
            UserId = user.Id,
            Type = type,
            AccountId = account.Id,
            CategoryId = category.Id,
            Amount = amount,
            Description = description,
            Frequency = RecurrenceFrequency.Monthly,
            StartDate = start.AddDays(day - 1),
            NextRunDate = start.AddDays(day - 1),
            CreatedAt = now,
        };
        db.RecurringTemplates.AddRange(
            Template(TransactionType.Income, card, Cat("Зарплата"), 54_000m, "Зарплата", 5),
            Template(TransactionType.Expense, card, Cat("Житло"), 15_000m, "Оренда квартири", 1),
            Template(TransactionType.Expense, card, Cat("Зв'язок та інтернет"), 250m, "Домашній інтернет", 10),
            Template(TransactionType.Expense, credit, Cat("Підписки"), 299m, "Netflix", 12),
            Template(TransactionType.Expense, credit, Cat("Підписки"), 199m, "Spotify", 18));

        db.Budgets.AddRange(
            new Budget { Id = Guid.CreateVersion7(), UserId = user.Id, CategoryId = Cat("Продукти").Id, Amount = 10_000m, CreatedAt = now },
            new Budget { Id = Guid.CreateVersion7(), UserId = user.Id, CategoryId = Cat("Кафе та ресторани").Id, Amount = 3_000m, CreatedAt = now },
            new Budget { Id = Guid.CreateVersion7(), UserId = user.Id, CategoryId = Cat("Транспорт").Id, Amount = 2_500m, CreatedAt = now },
            new Budget { Id = Guid.CreateVersion7(), UserId = user.Id, CategoryId = Cat("Розваги").Id, Amount = 1_500m, CreatedAt = now });

        await db.SaveChangesAsync(ct);
        var booked = await recurring.ProcessDueAsync(user.Id, ct);
        logger.LogInformation("Demo account {Email} created: {Count} operations, {Recurring} from recurring templates",
            email, transactions.Count + booked, booked);
    }

    private decimal Amount(int min, int max) => Math.Round(min + (decimal)_random.NextDouble() * (max - min), 2);

    private string Pick(params string[] options) => options[_random.Next(options.Length)];

    // Fallback rates for an offline demo: a smooth line per currency. Real NBU rates (loaded by the background job) win.
    private static readonly Dictionary<string, (decimal From, decimal To)> RateLines = new()
    {
        ["USD"] = (41.80m, 42.40m),
        ["EUR"] = (47.60m, 49.10m),
    };

    private static decimal SeedRate(string currency, DateOnly date, DateOnly start, DateOnly end)
    {
        var (from, to) = RateLines[currency];
        var span = Math.Max(1, end.DayNumber - start.DayNumber);
        var t = Math.Clamp((decimal)(date.DayNumber - start.DayNumber) / span, 0, 1);
        return Math.Round(from + (to - from) * t, 4);
    }

    /// <summary>Weekly rates for the demo period, inserted only where no rate exists (never overwrites NBU data).</summary>
    private async Task SeedRatesAsync(DateOnly start, DateOnly today, CancellationToken ct)
    {
        const string sql = """
            INSERT INTO exchange_rates (date, from_currency, to_currency, rate, source)
            VALUES (@Date, @FromCurrency, 'UAH', @Rate, 'seed')
            ON CONFLICT (from_currency, to_currency, date) DO NOTHING
            """;
        var rows = new List<object>();
        for (var date = start; date <= today; date = date.AddDays(7))
        {
            foreach (var currency in RateLines.Keys)
                rows.Add(new { Date = date, FromCurrency = currency, Rate = SeedRate(currency, date, start, today) });
        }
        await db.Database.GetDbConnection().ExecuteAsync(new CommandDefinition(sql, rows, cancellationToken: ct));
    }
}
