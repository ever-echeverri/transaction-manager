using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using AntiFraud.Worker.Domain.Entities.FraudAssessment;
using AntiFraud.Worker.Domain.Entities.Transaction.ValueObjects;

namespace AntiFraud.Worker.Persistence.Configurations;

public sealed class FraudAssessmentConfiguration : IEntityTypeConfiguration<FraudAssessment>
{
    public void Configure(EntityTypeBuilder<FraudAssessment> builder)
    {
        builder.ToTable("FraudAssessments");

        builder.HasKey(assessment => assessment.TransactionId);
        builder
            .Property(assessment => assessment.TransactionId)
            .HasColumnName("TransactionId")
            .HasColumnType("uuid")
            .ValueGeneratedNever();

        builder
            .Property(assessment => assessment.SourceAccountId)
            .HasColumnName("SourceAccountId")
            .HasColumnType("uuid")
            .HasConversion(account => account.Value, value => AccountId.From(value))
            .IsRequired();

        builder.OwnsOne(assessment => assessment.Amount, amount =>
        {
            amount
                .Property(value => value.Value)
                .HasColumnName("Amount")
                .HasColumnType("numeric(18,2)")
                .IsRequired();
        });

        builder
            .Property(assessment => assessment.TransferType)
            .HasColumnName("TransferType")
            .HasColumnType("character varying(20)")
            .HasMaxLength(20)
            .HasConversion<string>()
            .IsRequired();

        builder
            .Property(assessment => assessment.Status)
            .HasColumnName("Status")
            .HasColumnType("character varying(20)")
            .HasMaxLength(20)
            .HasConversion<string>()
            .IsRequired();

        builder
            .Property(assessment => assessment.OccurredAtUtc)
            .HasColumnName("OccurredAtUtc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder
            .Property(assessment => assessment.EvaluatedAtUtc)
            .HasColumnName("EvaluatedAtUtc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder
            .Property(assessment => assessment.RejectionReason)
            .HasColumnName("RejectionReason")
            .HasColumnType("character varying(500)")
            .HasMaxLength(500);

        builder
            .HasIndex(assessment => new
            {
                assessment.SourceAccountId,
                assessment.TransferType,
                assessment.OccurredAtUtc,
            })
            .HasDatabaseName("IX_FraudAssessments_SourceAccountId_TransferType_OccurredAtUtc");
    }
}
