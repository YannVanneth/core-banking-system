using CoreBankingSystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoreBankingSystem.Infrastructure.Persistence.Configurations;

public sealed class BankAccountConfiguration : IEntityTypeConfiguration<BankAccount>
{
    public void Configure(EntityTypeBuilder<BankAccount> builder)
    {
        builder.ToTable("bank_accounts", table =>
        {
            table.HasCheckConstraint("ck_bank_accounts_balance_non_negative", "\"Balance\" >= 0");
        });

        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id)
            .ValueGeneratedNever();

        builder.Property(a => a.AccountNumber)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(a => a.CustomerId)
            .IsRequired();

        builder.Property(a => a.AccountType)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(32);

        builder.Property(a => a.Currency)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(16);

        builder.Property(a => a.Balance)
            .IsRequired()
            .HasPrecision(18, 2);

        builder.Property(a => a.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(32);

        builder.Property(a => a.ConcurrencyStamp)
            .IsRequired()
            .IsConcurrencyToken();

        builder.Property(a => a.CreatedAt)
            .IsRequired();

        builder.Ignore(a => a.CurrentBalance);

        builder.HasIndex(a => a.AccountNumber)
            .IsUnique()
            .HasDatabaseName("ux_bank_accounts_account_number");

        builder.HasIndex(a => a.CustomerId)
            .HasDatabaseName("ix_bank_accounts_customer_id");

        builder.Navigation(a => a.LedgerEntries)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(a => a.LedgerEntries)
            .WithOne(l => l.BankAccount)
            .HasForeignKey(l => l.BankAccountId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
