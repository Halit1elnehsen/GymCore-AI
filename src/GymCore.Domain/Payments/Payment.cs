using GymCore.Domain.Common;

namespace GymCore.Domain.Payments;

public sealed class Payment
{
    private Payment() { }

    public long Id { get; private set; }
    public long MembershipId { get; private set; }
    public decimal Amount { get; private set; }
    public PaymentMethod Method { get; private set; }
    public DateTimeOffset PaidAt { get; private set; }

    public static Payment Create(long membershipId, decimal amount, PaymentMethod method, DateTimeOffset now)
    {
        if (membershipId <= 0)
            throw new DomainException("payment.membership.invalid");
        if (amount <= 0 || amount > 9_999_999_999.99m || decimal.Round(amount, 2) != amount)
            throw new DomainException("payment.amount.invalid");
        if (!Enum.IsDefined(method))
            throw new DomainException("payment.method.invalid");
        return new Payment
        {
            MembershipId = membershipId,
            Amount = amount,
            Method = method,
            PaidAt = now.ToUniversalTime()
        };
    }
}
