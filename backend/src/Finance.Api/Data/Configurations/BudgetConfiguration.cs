using Finance.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Finance.Api.Data.Configurations;

public sealed class ExchangeRateConfiguration : IEntityTypeConfiguration<ExchangeRate>
{
    public void Configure(EntityTypeBuilder<ExchangeRate> b)
    {
        b.ToTable("exchange_rates", t =>
        {
            t.HasCheckConstraint("ck_exchange_rates_rate_positive", "rate > 0");
            t.HasCheckConstraint("ck_exchange_rates_pair", "from_currency <> to_currency");
        });
        // Primary key order serves "latest rate on or before a date" lookups for a currency pair.
        b.HasKey(r => new { r.FromCurrency, r.ToCurrency, r.Date });
        b.Property(r => r.FromCurrency).HasMaxLength(3).IsFixedLength();
        b.Property(r => r.ToCurrency).HasMaxLength(3).IsFixedLength();
        b.Property(r => r.Rate).HasPrecision(18, 8);
        b.Property(r => r.Source).HasMaxLength(16);
    }
}

public sealed class BudgetConfiguration : IEntityTypeConfiguration<Budget>
{
    public void Configure(EntityTypeBuilder<Budget> b)
    {
        b.ToTable("budgets", t => t.HasCheckConstraint("ck_budgets_amount_positive", "amount > 0"));
        b.Property(x => x.Amount).HasPrecision(18, 2);
        b.HasOne(x => x.Category).WithMany()
            .HasForeignKey(x => new { x.CategoryId, x.UserId })
            .HasPrincipalKey(c => new { c.Id, c.UserId })
            .OnDelete(DeleteBehavior.Cascade);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        // One open budget per category.
        b.HasIndex(x => new { x.UserId, x.CategoryId }).IsUnique().HasFilter("closed_at IS NULL");
    }
}
