using CoreBankingSystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoreBankingSystem.Infrastructure.Persistence.Configurations;

public sealed class LedgerEntryConfiguration : IEntityTypeConfiguration<LedgerEntry>
{
    public void Configure(EntityTypeBuilder<LedgerEntry> builder)
    {
        builder.ToTable("ledger_entries", table =>
        {
            table.HasCheckConstraint("ck_ledger_entries_amount_positive", "\"Amount\" > 0");
            table.HasCheckConstraint("ck_ledger_entries_balance_after_non_negative", "\"BalanceAfter\" >= 0");
        });

        builder.HasKey(l => l.Id);
        builder.Property(l => l.Id)
            .ValueGeneratedNever();

        builder.Property(l => l.TransactionId)
            .IsRequired();

        builder.Property(l => l.BankAccountId)
            .IsRequired();

        builder.Property(l => l.EntryType)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(16);

        builder.Property(l => l.Currency)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(16);

        builder.Property(l => l.Amount)
            .IsRequired()
            .HasPrecision(18, 2);

        builder.Property(l => l.BalanceAfter)
            .IsRequired()
            .HasPrecision(18, 2);

        builder.Property(l => l.Description)
            .HasMaxLength(500);

        builder.Property(l => l.CreatedAt)
            .IsRequired();

        builder.HasIndex(l => l.TransactionId)
            .HasDatabaseName("ix_ledger_entries_transaction_id");

        builder.HasIndex(l => new { l.BankAccountId, l.CreatedAt })
            .HasDatabaseName("ix_ledger_entries_account_created_at");
    }
}
