using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TransactionService.Domain.Entities.Transaction;
using TransactionService.Domain.Entities.Transaction.ValueObjects;

namespace TransactionService.Infrastructure.Persistence.Configurations;

public sealed class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> builder)
    {
        builder.ToTable("Transactions");

        builder.HasKey(transaction => transaction.Id);
        builder
            .Property(transaction => transaction.Id)
            .HasColumnName("Id")
            .HasColumnType("uuid")
            .ValueGeneratedNever();

        builder
            .Property(transaction => transaction.SourceAccountId)
            .HasColumnName("SourceAccountId")
            .HasColumnType("uuid")
            .HasConversion(account => account.Value, value => AccountId.From(value))
            .IsRequired();

        builder
            .Property(transaction => transaction.TargetAccountId)
            .HasColumnName("TargetAccountId")
            .HasColumnType("uuid")
            .HasConversion(account => account.Value, value => AccountId.From(value))
            .IsRequired();

        builder.OwnsOne(transaction => transaction.Amount, amount =>
        {
            amount
                .Property(value => value.Value)
                .HasColumnName("Amount")
                .HasColumnType("numeric(18,2)")
                .IsRequired();
        });
        builder.Navigation(transaction => transaction.Amount).IsRequired();

        builder
            .Property(transaction => transaction.TransferType)
            .HasColumnName("TransferType")
            .HasColumnType("character varying(20)")
            .HasMaxLength(20)
            .HasConversion<string>()
            .IsRequired();

        builder
            .Property(transaction => transaction.Status)
            .HasColumnName("Status")
            .HasColumnType("character varying(20)")
            .HasMaxLength(20)
            .HasConversion<string>()
            .IsRequired();

        builder
            .Property(transaction => transaction.OccurredAtUtc)
            .HasColumnName("OccurredAtUtc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder
            .Property(transaction => transaction.CreatedAtUtc)
            .HasColumnName("CreatedAtUtc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder
            .Property(transaction => transaction.UpdatedAtUtc)
            .HasColumnName("UpdatedAtUtc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder
            .Property(transaction => transaction.RejectionReason)
            .HasColumnName("RejectionReason")
            .HasColumnType("character varying(500)")
            .HasMaxLength(500);

        builder
            .HasIndex(transaction => transaction.CreatedAtUtc)
            .HasDatabaseName("IX_Transactions_CreatedAtUtc");
        builder
            .HasIndex(transaction => transaction.Status)
            .HasDatabaseName("IX_Transactions_Status");
    }
}
