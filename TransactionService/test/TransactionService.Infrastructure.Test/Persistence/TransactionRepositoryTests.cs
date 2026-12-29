using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using TransactionService.Domain.Entities.Transaction.Enums;
using TransactionService.Domain.Repositories;
using TransactionService.Infrastructure.Persistence;
using TransactionService.Infrastructure.Persistence.Repositories;
using TransactionService.Test.Data.Mothers;

namespace TransactionService.Infrastructure.Test.Persistence;

public sealed class TransactionRepositoryTests
{
    private static TransactionDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<TransactionDbContext>()
            .UseInMemoryDatabase($"transactions-infra-tests-{Guid.NewGuid()}")
            .Options;
        return new TransactionDbContext(options);
    }

    [Fact]
    public async Task Add_and_get_by_id_roundtrip_transaction()
    {
        // Arrange
        await using var context = CreateContext();
        var repository = new TransactionRepository(context);
        var unitOfWork = new UnitOfWork(context);
        var transaction = TransactionMother.Create(amount: 750m, transferType: TransferType.External);

        // Act
        await repository.AddAsync(transaction);
        await unitOfWork.SaveChangesAsync();
        var loaded = await repository.GetByIdAsync(transaction.Id);

        // Asserts callback
        loaded.Should().NotBeNull();
        loaded!.Id.Should().Be(transaction.Id);
        loaded.SourceAccountId.Should().Be(transaction.SourceAccountId);
        loaded.TargetAccountId.Should().Be(transaction.TargetAccountId);
        loaded.Amount.Should().Be(transaction.Amount);
        loaded.TransferType.Should().Be(TransferType.External);
        loaded.Status.Should().Be(TransactionStatus.Pending);
    }

    [Fact]
    public async Task Get_by_id_returns_null_when_transaction_does_not_exist()
    {
        // Arrange
        await using var context = CreateContext();
        var repository = new TransactionRepository(context);
        var missingId = Guid.NewGuid();

        // Act
        var loaded = await repository.GetByIdAsync(missingId);

        // Asserts callback
        loaded.Should().BeNull();
    }

    [Fact]
    public async Task List_filters_by_status_orders_by_amount_and_paginates()
    {
        // Arrange
        await using var context = CreateContext();
        var repository = new TransactionRepository(context);
        var unitOfWork = new UnitOfWork(context);

        var approved1 = TransactionMother.Create(amount: 100m);
        approved1.UpdateStatus(TransactionStatus.Approved, null, DateTime.UtcNow);
        var approved2 = TransactionMother.Create(amount: 300m);
        approved2.UpdateStatus(TransactionStatus.Approved, null, DateTime.UtcNow);
        var pending = TransactionMother.Create(amount: 200m);
        var rejected = TransactionMother.Create(amount: 400m);
        rejected.UpdateStatus(TransactionStatus.Rejected, "Transaction amount cannot exceed: 2000", DateTime.UtcNow);

        await repository.AddAsync(approved1);
        await repository.AddAsync(approved2);
        await repository.AddAsync(pending);
        await repository.AddAsync(rejected);
        await unitOfWork.SaveChangesAsync();

        // Act
        var (page1, totalCount) = await repository.ListAsync(
            page: 1,
            pageSize: 1,
            searchTerm: null,
            status: TransactionStatus.Approved,
            sortBy: "amount",
            sortOrder: "desc"
        );
        var (page2, _) = await repository.ListAsync(
            page: 2,
            pageSize: 1,
            searchTerm: null,
            status: TransactionStatus.Approved,
            sortBy: "amount",
            sortOrder: "desc"
        );

        // Asserts callback
        totalCount.Should().Be(2);
        page1.Should().ContainSingle();
        page1[0].Amount.Value.Should().Be(300m);
        page2.Should().ContainSingle();
        page2[0].Amount.Value.Should().Be(100m);
    }

    [Fact]
    public async Task List_without_filters_returns_all_sorted_desc_by_created_at()
    {
        // Arrange
        await using var context = CreateContext();
        var repository = new TransactionRepository(context);
        var unitOfWork = new UnitOfWork(context);

        var older = TransactionMother.Create(occurredAtUtc: new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc));
        var newer = TransactionMother.Create(occurredAtUtc: new DateTime(2026, 1, 2, 10, 0, 0, DateTimeKind.Utc));
        await repository.AddAsync(older);
        await repository.AddAsync(newer);
        await unitOfWork.SaveChangesAsync();

        // Act
        var (items, totalCount) = await repository.ListAsync(
            page: 1,
            pageSize: 10,
            searchTerm: null,
            status: null,
            sortBy: "createdAtUtc",
            sortOrder: "desc"
        );

        // Asserts callback
        totalCount.Should().Be(2);
        items.Should().HaveCount(2);
        items[0].Id.Should().Be(newer.Id);
    }

    [Fact]
    public async Task Summary_returns_counts_and_amounts_by_status()
    {
        // Arrange
        await using var context = CreateContext();
        var repository = new TransactionRepository(context);
        var unitOfWork = new UnitOfWork(context);

        var pending = TransactionMother.Create(amount: 1000m);
        var approved = TransactionMother.Create(amount: 2000m);
        approved.UpdateStatus(TransactionStatus.Approved, null, DateTime.UtcNow);
        var rejected = TransactionMother.Create(amount: 500m);
        rejected.UpdateStatus(TransactionStatus.Rejected, "Transaction amount cannot exceed: 2000", DateTime.UtcNow);

        await repository.AddAsync(pending);
        await repository.AddAsync(approved);
        await repository.AddAsync(rejected);
        await unitOfWork.SaveChangesAsync();

        // Act
        var summary = await repository.GetSummaryAsync();

        // Asserts callback
        summary.TotalCount.Should().Be(3);
        summary.PendingCount.Should().Be(1);
        summary.ApprovedCount.Should().Be(1);
        summary.RejectedCount.Should().Be(1);
        summary.PendingAmount.Should().Be(1000m);
        summary.ApprovedAmount.Should().Be(2000m);
        summary.RejectedAmount.Should().Be(500m);
        summary.TotalAmount.Should().Be(3500m);
    }

    [Fact]
    public async Task Summary_returns_zeros_when_there_are_no_transactions()
    {
        // Arrange
        await using var context = CreateContext();
        var repository = new TransactionRepository(context);

        // Act
        var summary = await repository.GetSummaryAsync();

        // Asserts callback
        summary.TotalCount.Should().Be(0);
        summary.TotalAmount.Should().Be(0m);
        summary.PendingAmount.Should().Be(0m);
        summary.ApprovedAmount.Should().Be(0m);
        summary.RejectedAmount.Should().Be(0m);
    }
}
