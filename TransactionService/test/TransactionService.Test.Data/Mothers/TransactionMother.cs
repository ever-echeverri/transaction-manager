using TransactionService.Domain.Entities.Transaction;
using TransactionService.Domain.Entities.Transaction.Enums;

namespace TransactionService.Test.Data.Mothers;

public static class TransactionMother
{
    public static readonly Guid DefaultSourceAccountId = Guid.Parse(
        "11111111-1111-1111-1111-111111111111"
    );
    public static readonly Guid DefaultTargetAccountId = Guid.Parse(
        "22222222-2222-2222-2222-222222222222"
    );
    public static readonly DateTime DefaultOccurredAtUtc = new(
        2026,
        1,
        15,
        10,
        0,
        0,
        DateTimeKind.Utc
    );

    public static Transaction Create(
        Guid? sourceAccountId = null,
        Guid? targetAccountId = null,
        TransferType transferType = TransferType.Internal,
        decimal amount = 100m,
        DateTime? occurredAtUtc = null
    )
    {
        return Transaction.Create(
            sourceAccountId ?? DefaultSourceAccountId,
            targetAccountId ?? DefaultTargetAccountId,
            transferType,
            amount,
            occurredAtUtc ?? DefaultOccurredAtUtc
        );
    }
}
