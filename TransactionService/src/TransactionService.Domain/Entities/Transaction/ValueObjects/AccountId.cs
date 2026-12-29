using TransactionService.Domain.SharedKernel;

namespace TransactionService.Domain.Entities.Transaction.ValueObjects;

public sealed class AccountId : IEquatable<AccountId>
{
    public Guid Value { get; private set; }

    private AccountId() { }

    private AccountId(Guid value)
    {
        Value = value;
    }

    public static AccountId Create(Guid value, string role)
    {
        if (value == Guid.Empty)
            throw new DomainException($"{role} account ID cannot be empty.");

        return new AccountId(value);
    }

    public static AccountId From(Guid value) => new(value);

    public bool Equals(AccountId? other) => other is not null && Value == other.Value;

    public override bool Equals(object? obj) => obj is AccountId other && Equals(other);

    public override int GetHashCode() => Value.GetHashCode();

    public override string ToString() => Value.ToString();
}
