using Finance.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Finance.Api.Data.Configurations;

public sealed class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> b)
    {
        b.ToTable("transactions", t =>
        {
            t.HasCheckConstraint("ck_transactions_type", "type IN ('Expense', 'Income', 'Transfer')");
            t.HasCheckConstraint("ck_transactions_amount_positive", "amount > 0");
            t.HasCheckConstraint("ck_transactions_shape",
                "(type = 'Transfer' AND category_id IS NULL AND to_account_id IS NOT NULL AND to_account_id <> account_id " +
                "AND to_amount IS NOT NULL AND to_amount > 0) " +
                "OR (type IN ('Income', 'Expense') AND category_id IS NOT NULL AND to_account_id IS NULL AND to_amount IS NULL)");
        });

        b.Property(t => t.Type).HasConversion<string>().HasMaxLength(16);
        b.Property(t => t.Amount).HasPrecision(18, 2);
        b.Property(t => t.ToAmount).HasPrecision(18, 2);
        b.Property(t => t.Description).HasMaxLength(500);

        b.HasOne(t => t.Account).WithMany()
            .HasForeignKey(t => new { t.AccountId, t.UserId })
            .HasPrincipalKey(a => new { a.Id, a.UserId })
            .OnDelete(DeleteBehavior.Restrict);
        b.HasOne(t => t.ToAccount).WithMany()
            .HasForeignKey(t => new { t.ToAccountId, t.UserId })
            .HasPrincipalKey(a => new { a.Id, a.UserId })
            .OnDelete(DeleteBehavior.Restrict);
        b.HasOne(t => t.Category).WithMany()
            .HasForeignKey(t => new { t.CategoryId, t.UserId })
            .HasPrincipalKey(c => new { c.Id, c.UserId })
            .OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>().WithMany().HasForeignKey(t => t.UserId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<RecurringTemplate>().WithMany().HasForeignKey(t => t.RecurringTemplateId).OnDelete(DeleteBehavior.SetNull);
        // Re-running the recurring job can never book the same occurrence twice.
        b.HasIndex(t => new { t.RecurringTemplateId, t.OccurrenceDate }).IsUnique();

        // The composite foreign keys above also create indexes (account_id, user_id) and (to_account_id, user_id),
        // which serve lookups by account_id / to_account_id.
        b.HasIndex(t => new { t.UserId, t.Date }).IsDescending(false, true);
        b.HasIndex(t => new { t.UserId, t.CategoryId, t.Date });
    }
}
