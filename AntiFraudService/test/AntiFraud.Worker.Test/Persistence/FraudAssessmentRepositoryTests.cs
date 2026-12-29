using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using AntiFraud.Worker.Domain.Entities.Transaction.Enums;
using AntiFraud.Worker.Domain.Repositories;
using AntiFraud.Worker.Persistence;
using AntiFraud.Worker.Persistence.Repositories;
using AntiFraud.Worker.Test.Data.Mothers;

namespace AntiFraud.Worker.Test.Persistence;

public sealed class FraudAssessmentRepositoryTests
{
    private static AntiFraudDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AntiFraudDbContext>()
            .UseInMemoryDatabase($"antifraud-repository-tests-{Guid.NewGuid()}")
            .Options;
        return new AntiFraudDbContext(options);
    }

    [Fact]
    public async Task Add_and_exists_roundtrip_assessment()
    {
        // Arrange
        await using var context = CreateContext();
        var repository = new FraudAssessmentRepository(context);
        var unitOfWork = new UnitOfWork(context);
        var assessment = FraudAssessmentMother.Create(amount: 750m);

        // Act
        await repository.AddAsync(assessment);
        await unitOfWork.SaveChangesAsync();
        var exists = await repository.ExistsAsync(assessment.TransactionId);
        var missing = await repository.ExistsAsync(Guid.NewGuid());

        // Asserts callback
        exists.Should().BeTrue();
        missing.Should().BeFalse();
    }

    [Fact]
    public async Task Get_daily_total_sums_only_same_account_inside_utc_date_range()
    {
        // Arrange
        await using var context = CreateContext();
        var repository = new FraudAssessmentRepository(context);
        var unitOfWork = new UnitOfWork(context);
        var sourceAccountId = TransactionMother.DefaultSourceAccountId;
        var otherAccountId = Guid.Parse("99999999-9999-4999-8999-999999999999");
        var dayStartUtc = new DateTime(2026, 4, 20, 0, 0, 0, DateTimeKind.Utc);
        var dayEndUtc = dayStartUtc.AddDays(1);

        var insideStart = FraudAssessmentMother.Create(
            transactionId: Guid.NewGuid(),
            sourceAccountId: sourceAccountId,
            amount: 1000m,
            occurredAtUtc: dayStartUtc
        );
        var insideMiddle = FraudAssessmentMother.Create(
            transactionId: Guid.NewGuid(),
            sourceAccountId: sourceAccountId,
            amount: 2500m,
            occurredAtUtc: dayStartUtc.AddHours(12)
        );
        var atEndExclusive = FraudAssessmentMother.Create(
            transactionId: Guid.NewGuid(),
            sourceAccountId: sourceAccountId,
            amount: 4000m,
            occurredAtUtc: dayEndUtc
        );
        var previousDay = FraudAssessmentMother.Create(
            transactionId: Guid.NewGuid(),
            sourceAccountId: sourceAccountId,
            amount: 5000m,
            occurredAtUtc: dayStartUtc.AddSeconds(-1)
        );
        var otherAccount = FraudAssessmentMother.Create(
            transactionId: Guid.NewGuid(),
            sourceAccountId: otherAccountId,
            amount: 6000m,
            occurredAtUtc: dayStartUtc.AddHours(8)
        );
        var externalSameAccount = FraudAssessmentMother.Create(
            transactionId: Guid.NewGuid(),
            sourceAccountId: sourceAccountId,
            amount: 7000m,
            transferType: TransferType.External,
            occurredAtUtc: dayStartUtc.AddHours(9)
        );

        await repository.AddAsync(insideStart);
        await repository.AddAsync(insideMiddle);
        await repository.AddAsync(atEndExclusive);
        await repository.AddAsync(previousDay);
        await repository.AddAsync(otherAccount);
        await repository.AddAsync(externalSameAccount);
        await unitOfWork.SaveChangesAsync();

        // Act
        var internalTotal = await repository.GetDailyTotalAsync(
            sourceAccountId,
            TransferType.Internal,
            dayStartUtc,
            dayEndUtc
        );
        var externalTotal = await repository.GetDailyTotalAsync(
            sourceAccountId,
            TransferType.External,
            dayStartUtc,
            dayEndUtc
        );

        // Asserts callback
        internalTotal.Should().Be(3500m);
        externalTotal.Should().Be(7000m);
    }

    [Fact]
    public async Task Get_daily_total_returns_zero_when_there_are_no_matching_assessments()
    {
        // Arrange
        await using var context = CreateContext();
        var repository = new FraudAssessmentRepository(context);
        var dayStartUtc = new DateTime(2026, 4, 20, 0, 0, 0, DateTimeKind.Utc);

        // Act
        var total = await repository.GetDailyTotalAsync(
            TransactionMother.DefaultSourceAccountId,
            TransferType.Internal,
            dayStartUtc,
            dayStartUtc.AddDays(1)
        );

        // Asserts callback
        total.Should().Be(0m);
    }

    [Fact]
    public async Task Rejected_assessment_persists_rejection_reason()
    {
        // Arrange
        await using var context = CreateContext();
        var repository = new FraudAssessmentRepository(context);
        var unitOfWork = new UnitOfWork(context);
        var assessment = FraudAssessmentMother.Create(
            transactionId: Guid.NewGuid(),
            amount: 2500m,
            transferType: TransferType.Internal,
            status: TransactionStatus.Rejected,
            rejectionReason: "Transaction amount cannot exceed: 2000"
        );

        // Act
        await repository.AddAsync(assessment);
        await unitOfWork.SaveChangesAsync();
        var loaded = await context
            .FraudAssessments.AsNoTracking()
            .SingleAsync(item => item.TransactionId == assessment.TransactionId);

        // Asserts callback
        loaded.Status.Should().Be(TransactionStatus.Rejected);
        loaded.TransferType.Should().Be(TransferType.Internal);
        loaded.RejectionReason.Should().Be("Transaction amount cannot exceed: 2000");
        loaded.Amount.Value.Should().Be(2500m);
        loaded.SourceAccountId.Value.Should().Be(TransactionMother.DefaultSourceAccountId);
    }
}
