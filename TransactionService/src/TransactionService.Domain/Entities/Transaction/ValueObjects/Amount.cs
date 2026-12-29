using System.Globalization;
using TransactionService.Domain.SharedKernel;

namespace TransactionService.Domain.Entities.Transaction.ValueObjects;

public sealed class Amount : IEquatable<Amount>
{
    public decimal Value { get; private set; }

    private Amount() { }

    private Amount(decimal value)
    {
        Value = value;
    }

    public static Amount Create(decimal value)
    {
        if (value <= 0m)
            throw new DomainException("Transaction amount must be greater than zero.");

        return new Amount(value);
    }

    public static Amount From(decimal value) => new(value);

    public bool Equals(Amount? other) => other is not null && Value == other.Value;

    public override bool Equals(object? obj) => obj is Amount other && Equals(other);

    public override int GetHashCode() => Value.GetHashCode();

    public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);
}
