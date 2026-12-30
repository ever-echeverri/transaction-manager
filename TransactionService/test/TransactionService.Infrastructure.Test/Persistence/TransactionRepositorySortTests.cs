using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using TransactionService.Domain.Entities.Transaction;
using TransactionService.Domain.Entities.Transaction.Enums;
using TransactionService.Infrastructure.Persistence;
using TransactionService.Infrastructure.Persistence.Repositories;

namespace TransactionService.Infrastructure.Test.Persistence;

public sealed class TransactionRepositorySortTests
{
    private static TransactionDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<TransactionDbContext>()
            .UseInMemoryDatabase($"transactions-sort-tests-{Guid.NewGuid()}")
            .Options;
        return new TransactionDbContext(options);
    }

    private static Transaction Create(
        decimal amount,
        DateTime occurredAtUtc,
        TransferType transferType
    )
    {
        return Transaction.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            transferType,
            amount,
            occurredAtUtc
        );
    }

    private static async Task<List<Guid>> ListIdsAsync(
        TransactionRepository repository,
        string sortBy,
        string sortOrder
    )
    {
        var (items, _) = await repository.ListAsync(
            1,
            10,
            null,
            null,
            sortBy,
            sortOrder
        );
        return items.Select(item => item.Id).ToList();
    }

    [Fact]
    public async Task List_sort_by_occurred_at_utc_orders_asc_and_desc()
    {
        // Arrange
        await using var context = CreateContext();
        var repository = new TransactionRepository(context);
        var unitOfWork = new UnitOfWork(context);
        var first = Create(300m, new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc), TransferType.Internal);
        var second = Create(100m, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), TransferType.External);
        var third = Create(200m, new DateTime(2026, 1, 3, 0, 0, 0, DateTimeKind.Utc), TransferType.Internal);
        await repository.AddAsync(first);
        await repository.AddAsync(second);
        await repository.AddAsync(third);
        await unitOfWork.SaveChangesAsync();

        // Act
        var asc = await ListIdsAsync(repository, "occurredAtUtc", "asc");
        var desc = await ListIdsAsync(repository, "occurredAtUtc", "desc");

        // Asserts callback
        asc.Should().Equal(second.Id, first.Id, third.Id);
        desc.Should().Equal(third.Id, first.Id, second.Id);
    }

    [Fact]
    public async Task List_sort_by_amount_orders_asc_and_desc()
    {
        // Arrange
        await using var context = CreateContext();
        var repository = new TransactionRepository(context);
        var unitOfWork = new UnitOfWork(context);
        var first = Create(300m, new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc), TransferType.Internal);
        var second = Create(100m, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), TransferType.External);
        var third = Create(200m, new DateTime(2026, 1, 3, 0, 0, 0, DateTimeKind.Utc), TransferType.Internal);
        await repository.AddAsync(first);
        await repository.AddAsync(second);
        await repository.AddAsync(third);
        await unitOfWork.SaveChangesAsync();

        // Act
        var asc = await ListIdsAsync(repository, "amount", "asc");
        var desc = await ListIdsAsync(repository, "amount", "desc");

        // Asserts callback
        asc.Should().Equal(second.Id, third.Id, first.Id);
        desc.Should().Equal(first.Id, third.Id, second.Id);
    }

    [Fact]
    public async Task List_sort_by_status_orders_asc_and_desc()
    {
        // Arrange
        await using var context = CreateContext();
        var repository = new TransactionRepository(context);
        var unitOfWork = new UnitOfWork(context);
        var rejected = Create(300m, new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc), TransferType.Internal);
        rejected.UpdateStatus(TransactionStatus.Rejected, "Rejected", DateTime.UtcNow);
        var approved = Create(100m, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), TransferType.External);
        approved.UpdateStatus(TransactionStatus.Approved, null, DateTime.UtcNow);
        await repository.AddAsync(rejected);
        await repository.AddAsync(approved);
        await unitOfWork.SaveChangesAsync();

        // Act
        var asc = await ListIdsAsync(repository, "status", "asc");
        var desc = await ListIdsAsync(repository, "status", "desc");

        // Asserts callback
        asc.Should().Equal(approved.Id, rejected.Id);
        desc.Should().Equal(rejected.Id, approved.Id);
    }

    [Fact]
    public async Task List_sort_by_transfer_type_orders_asc_and_desc()
    {
        // Arrange
        await using var context = CreateContext();
        var repository = new TransactionRepository(context);
        var unitOfWork = new UnitOfWork(context);
        var external = Create(300m, new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc), TransferType.External);
        var internalTransaction = Create(100m, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), TransferType.Internal);
        await repository.AddAsync(external);
        await repository.AddAsync(internalTransaction);
        await unitOfWork.SaveChangesAsync();

        // Act
        var asc = await ListIdsAsync(repository, "transferType", "asc");
        var desc = await ListIdsAsync(repository, "transferType", "desc");

        // Asserts callback
        asc.Should().HaveCount(2);
        desc.Should().HaveCount(2);
        asc.Should().Equal(desc.AsEnumerable().Reverse());
        asc.Should().NotEqual(desc);
    }

    [Fact]
    public async Task List_with_default_sort_orders_by_created_at_asc_and_desc()
    {
        // Arrange
        await using var context = CreateContext();
        var repository = new TransactionRepository(context);
        var unitOfWork = new UnitOfWork(context);
        var first = Create(300m, new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc), TransferType.Internal);
        var second = Create(100m, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), TransferType.External);
        var third = Create(200m, new DateTime(2026, 1, 3, 0, 0, 0, DateTimeKind.Utc), TransferType.Internal);
        await repository.AddAsync(first);
        await repository.AddAsync(second);
        await repository.AddAsync(third);
        await unitOfWork.SaveChangesAsync();

        // Act
        var asc = await ListIdsAsync(repository, "unknownField", "asc");
        var desc = await ListIdsAsync(repository, "unknownField", "desc");

        // Asserts callback
        asc.Should().Equal(second.Id, first.Id, third.Id);
        desc.Should().Equal(third.Id, first.Id, second.Id);
    }
}