using Finance.Api.Auth;
using Finance.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options, ICurrentUser currentUser) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<UserSettings> UserSettings => Set<UserSettings>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<ExchangeRate> ExchangeRates => Set<ExchangeRate>();
    public DbSet<Budget> Budgets => Set<Budget>();
    public DbSet<RecurringTemplate> RecurringTemplates => Set<RecurringTemplate>();

    /// <summary>Used by the global query filters. Background jobs call <c>IgnoreQueryFilters()</c> explicitly.</summary>
    private Guid CurrentUserId => currentUser.UserIdOrNull ?? Guid.Empty;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        modelBuilder.Entity<Account>().HasQueryFilter(e => e.UserId == CurrentUserId);
        modelBuilder.Entity<Category>().HasQueryFilter(e => e.UserId == CurrentUserId);
        modelBuilder.Entity<Transaction>().HasQueryFilter(e => e.UserId == CurrentUserId);
        modelBuilder.Entity<Budget>().HasQueryFilter(e => e.UserId == CurrentUserId);
        modelBuilder.Entity<RecurringTemplate>().HasQueryFilter(e => e.UserId == CurrentUserId);
    }
}
