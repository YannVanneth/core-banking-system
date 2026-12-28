using CoreBankingSystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoreBankingSystem.Infrastructure.Persistence.Configurations;

public sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("customers");

        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id)
            .ValueGeneratedNever();

        builder.Property(c => c.CustomerNumber)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(c => c.FullName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(c => c.Email)
            .IsRequired()
            .HasMaxLength(254);

        builder.Property(c => c.PhoneNumber)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(c => c.NationalId)
            .HasMaxLength(50);

        builder.Property(c => c.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(32);

        builder.Property(c => c.CreatedAt)
            .IsRequired();

        builder.HasIndex(c => c.CustomerNumber)
            .IsUnique()
            .HasDatabaseName("ux_customers_customer_number");

        builder.HasIndex(c => c.Email)
            .IsUnique()
            .HasDatabaseName("ux_customers_email");

        builder.HasIndex(c => c.NationalId)
            .IsUnique()
            .HasFilter("\"NationalId\" IS NOT NULL")
            .HasDatabaseName("ux_customers_national_id");

        builder.Navigation(c => c.Accounts)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(c => c.Accounts)
            .WithOne(a => a.Customer)
            .HasForeignKey(a => a.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
