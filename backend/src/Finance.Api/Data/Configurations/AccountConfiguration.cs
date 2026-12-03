using Finance.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Finance.Api.Data.Configurations;

public sealed class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> b)
    {
        b.ToTable("accounts", t =>
        {
            t.HasCheckConstraint("ck_accounts_currency", "currency ~ '^[A-Z]{3}$'");
            t.HasCheckConstraint("ck_accounts_type", "type IN ('Cash', 'DebitCard', 'CreditCard', 'Savings')");
        });
        b.Property(a => a.Name).HasMaxLength(100);
        b.Property(a => a.Type).HasConversion<string>().HasMaxLength(16);
        b.Property(a => a.Currency).HasMaxLength(3).IsFixedLength();
        b.Property(a => a.InitialBalance).HasPrecision(18, 2);
        // (id, user_id) is the target of composite foreign keys, so the database itself guarantees
        // that a transaction never points at another user's account.
        b.HasAlternateKey(a => new { a.Id, a.UserId });
        b.HasIndex(a => a.UserId);
        b.HasOne<User>().WithMany().HasForeignKey(a => a.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> b)
    {
        b.ToTable("categories", t => t.HasCheckConstraint("ck_categories_type", "type IN ('Income', 'Expense')"));
        b.Property(c => c.Name).HasMaxLength(60);
        b.Property(c => c.Type).HasConversion<string>().HasMaxLength(16);
        b.Property(c => c.Icon).HasMaxLength(16);
        b.Property(c => c.Color).HasMaxLength(9);
        b.HasAlternateKey(c => new { c.Id, c.UserId });
        b.HasIndex(c => c.UserId);
        b.HasOne<User>().WithMany().HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
