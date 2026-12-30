using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using TransactionService.Domain.Entities.Transaction;
using TransactionService.Domain.Entities.Transaction.Enums;
using TransactionService.Infrastructure.Persistence;
using TransactionService.Infrastructure.Persistence.Repositories;
using TransactionService.Test.Data.Mothers;

namespace TransactionService.Infrastructure.Test.Persistence;

public sealed class TransactionRepositorySearchTests
{
    private static TransactionDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<TransactionDbContext>()
            .UseInMemoryDatabase($"transactions-search-tests-{Guid.NewGuid()}")
            .Options;
        return new TransactionDbContext(options);
    }

    private static Transaction Approved(Guid source, Guid target, decimal amount = 100m) 
    {
        var transaction = TransactionMother.Create(
            sourceAccountId: source,
            targetAccountId: target,
            amount: amount
        );
        transaction.UpdateStatus(TransactionStatus.Approved, null, DateTime.UtcNow);
        return transaction;
    }

    private static Transaction Rejected(
        Guid source,
        Guid target,
        string reason,
        TransferType transferType = TransferType.External,
        decimal amount = 200m
    )
    {
        var transaction = TransactionMother.Create(
            sourceAccountId: source,
            targetAccountId: target,
            transferType: transferType,
            amount: amount
        );
        transaction.UpdateStatus(TransactionStatus.Rejected, reason, DateTime.UtcNow);
        return transaction;
    }

    [Fact]
    public async Task List_search_by_status_name_is_case_insensitive()
    {
        // Arrange
        await using var context = CreateContext();
        var repository = new TransactionRepository(context);
        var unitOfWork = new UnitOfWork(context);
        var source = Guid.NewGuid();
        var target = Guid.NewGuid();
        var pending = TransactionMother.Create(sourceAccountId: source, targetAccountId: target);
        var approved = Approved(source, target);
        var rejected = Rejected(source, target, "Transaction amount cannot exceed: 2000");
        await repository.AddAsync(pending);
        await repository.AddAsync(approved);
        await repository.AddAsync(rejected);
        await unitOfWork.SaveChangesAsync();

        // Act
        var (pendingItems, pendingTotal) = await repository.ListAsync(
            1,
            10,
            "PENDING",
            null,
            "createdAtUtc",
            "desc"
        );
        var (approvedItems, approvedTotal) = await repository.ListAsync(
            1,
            10,
            "approved",
            null,
            "createdAtUtc",
            "desc"
        );

        // Asserts callback
        pendingTotal.Should().Be(1);
        pendingItems.Should().ContainSingle().Which.Id.Should().Be(pending.Id);
        approvedTotal.Should().Be(1);
        approvedItems.Should().ContainSingle().Which.Id.Should().Be(approved.Id);
    }

    [Fact]
    public async Task List_search_by_transfer_type_name_is_case_insensitive()
    {
        // Arrange
        await using var context = CreateContext();
        var repository = new TransactionRepository(context);
        var unitOfWork = new UnitOfWork(context);
        var source = Guid.NewGuid();
        var target = Guid.NewGuid();
        var internalTransaction = TransactionMother.Create(
            sourceAccountId: source,
            targetAccountId: target,
            transferType: TransferType.Internal
        );
        var externalTransaction = TransactionMother.Create(
            sourceAccountId: source,
            targetAccountId: target,
            transferType: TransferType.External
        );
        await repository.AddAsync(internalTransaction);
        await repository.AddAsync(externalTransaction);
        await unitOfWork.SaveChangesAsync();

        // Act
        var (items, totalCount) = await repository.ListAsync(
            1,
            10,
            "EXTERNAL",
            null,
            "createdAtUtc",
            "desc"
        );

        // Asserts callback
        totalCount.Should().Be(1);
        items.Should().ContainSingle().Which.Id.Should().Be(externalTransaction.Id);
    }

    [Fact]
    public async Task List_search_by_transaction_id_returns_matching_transaction()
    {
        // Arrange
        await using var context = CreateContext();
        var repository = new TransactionRepository(context);
        var unitOfWork = new UnitOfWork(context);
        var source = Guid.NewGuid();
        var target = Guid.NewGuid();
        var first = TransactionMother.Create(sourceAccountId: source, targetAccountId: target);
        var second = TransactionMother.Create(
            sourceAccountId: Guid.NewGuid(),
            targetAccountId: Guid.NewGuid()
        );
        await repository.AddAsync(first);
        await repository.AddAsync(second);
        await unitOfWork.SaveChangesAsync();

        // Act
        var (items, totalCount) = await repository.ListAsync(
            1,
            10,
            first.Id.ToString(),
            null,
            "createdAtUtc",
            "desc"
        );

        // Asserts callback
        totalCount.Should().Be(1);
        items.Should().ContainSingle().Which.Id.Should().Be(first.Id);
    }

    [Fact]
    public async Task List_search_by_source_or_target_account_guid_returns_matching_transactions()
    {
        // Arrange
        await using var context = CreateContext();
        var repository = new TransactionRepository(context);
        var unitOfWork = new UnitOfWork(context);
        var source = Guid.NewGuid();
        var target = Guid.NewGuid();
        var otherSource = Guid.NewGuid();
        var otherTarget = Guid.NewGuid();
        var fromSourceToTarget = TransactionMother.Create(
            sourceAccountId: source,
            targetAccountId: target
        );
        var fromOtherToTarget = TransactionMother.Create(
            sourceAccountId: otherSource,
            targetAccountId: target
        );
        var unrelated = TransactionMother.Create(
            sourceAccountId: otherSource,
            targetAccountId: otherTarget
        );
        await repository.AddAsync(fromSourceToTarget);
        await repository.AddAsync(fromOtherToTarget);
        await repository.AddAsync(unrelated);
        await unitOfWork.SaveChangesAsync();

        // Act
        var (bySource, sourceTotal) = await repository.ListAsync(
            1,
            10,
            source.ToString(),
            null,
            "createdAtUtc",
            "desc"
        );
        var (byTarget, targetTotal) = await repository.ListAsync(
            1,
            10,
            target.ToString(),
            null,
            "createdAtUtc",
            "desc"
        );

        // Asserts callback
        sourceTotal.Should().Be(1);
        bySource.Should().ContainSingle().Which.Id.Should().Be(fromSourceToTarget.Id);
        targetTotal.Should().Be(2);
        byTarget.Select(item => item.Id)
            .Should()
            .BeEquivalentTo([fromSourceToTarget.Id, fromOtherToTarget.Id]);
    }

    [Fact]
    public async Task List_search_by_rejection_reason_is_case_insensitive_and_treats_wildcards_literally()
    {
        // Arrange
        await using var context = CreateContext();
        var repository = new TransactionRepository(context);
        var unitOfWork = new UnitOfWork(context);
        var source = Guid.NewGuid();
        var target = Guid.NewGuid();
        var withPercentAndUnderscore = Rejected(
            source,
            target,
            "Total 100% over_limit amount cannot exceed: 2000"
        );
        var plainReason = Rejected(source, target, "Another rejection reason");
        await repository.AddAsync(withPercentAndUnderscore);
        await repository.AddAsync(plainReason);
        await unitOfWork.SaveChangesAsync();

        // Act
        var (byText, textTotal) = await repository.ListAsync(
            1,
            10,
            "AMOUNT CANNOT",
            null,
            "createdAtUtc",
            "desc"
        );
        var (byPercent, percentTotal) = await repository.ListAsync(
            1,
            10,
            "100%",
            null,
            "createdAtUtc",
            "desc"
        );
        var (onlyPercent, onlyPercentTotal) = await repository.ListAsync(
            1,
            10,
            "%",
            null,
            "createdAtUtc",
            "desc"
        );
        var (onlyUnderscore, onlyUnderscoreTotal) = await repository.ListAsync(
            1,
            10,
            "_",
            null,
            "createdAtUtc",
            "desc"
        );
        var (noMatches, noMatchesTotal) = await repository.ListAsync(
            1,
            10,
            "missing-value",
            null,
            "createdAtUtc",
            "desc"
        );

        // Asserts callback
        textTotal.Should().Be(1);
        byText.Should().ContainSingle().Which.Id.Should().Be(withPercentAndUnderscore.Id);
        percentTotal.Should().Be(1);
        byPercent.Should().ContainSingle().Which.Id.Should().Be(withPercentAndUnderscore.Id);
        onlyPercentTotal.Should().Be(1);
        onlyPercent.Should().ContainSingle().Which.Id.Should().Be(withPercentAndUnderscore.Id);
        onlyUnderscoreTotal.Should().Be(1);
        onlyUnderscore.Should().ContainSingle().Which.Id.Should().Be(withPercentAndUnderscore.Id);
        noMatchesTotal.Should().Be(0);
        noMatches.Should().BeEmpty();
    }
}