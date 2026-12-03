using Finance.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Finance.Api.Data.Configurations;

public sealed class RecurringTemplateConfiguration : IEntityTypeConfiguration<RecurringTemplate>
{
    public void Configure(EntityTypeBuilder<RecurringTemplate> b)
    {
        b.ToTable("recurring_templates", t =>
        {
            t.HasCheckConstraint("ck_recurring_templates_amount_positive", "amount > 0");
            t.HasCheckConstraint("ck_recurring_templates_type", "type IN ('Income', 'Expense')");
            t.HasCheckConstraint("ck_recurring_templates_frequency", "frequency IN ('Weekly', 'Monthly')");
        });
        b.Property(x => x.Type).HasConversion<string>().HasMaxLength(16);
        b.Property(x => x.Frequency).HasConversion<string>().HasMaxLength(16);
        b.Property(x => x.Amount).HasPrecision(18, 2);
        b.Property(x => x.Description).HasMaxLength(500);
        b.HasOne(x => x.Account).WithMany()
            .HasForeignKey(x => new { x.AccountId, x.UserId })
            .HasPrincipalKey(a => new { a.Id, a.UserId })
            .OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Category).WithMany()
            .HasForeignKey(x => new { x.CategoryId, x.UserId })
            .HasPrincipalKey(c => new { c.Id, c.UserId })
            .OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        // The job scans active templates that are due.
        b.HasIndex(x => x.NextRunDate).HasFilter("is_active");
    }
}
