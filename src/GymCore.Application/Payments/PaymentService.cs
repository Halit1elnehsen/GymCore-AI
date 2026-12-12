using GymCore.Application.Abstractions;
using GymCore.Domain.Common;
using GymCore.Domain.Payments;

namespace GymCore.Application.Payments;

public sealed class PaymentService(
    IMembershipRepository memberships,
    IPaymentRepository payments,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task<PaymentDto> RecordPaymentAsync(
        long membershipId,
        decimal amount,
        PaymentMethod method,
        CancellationToken ct)
    {
        var memberId = await memberships.GetMemberIdAsync(membershipId, ct)
            ?? throw new DomainException("payment.membership_not_found");

        var payment = await unitOfWork.ExecuteAsync(async token =>
        {
            await unitOfWork.LockMemberAsync(memberId, token);
            var membership = await memberships.GetAsync(membershipId, token)
                ?? throw new DomainException("payment.membership_not_found");
            if (membership.CancelledAt is not null)
                throw new DomainException("payment.membership_cancelled");

            var created = Payment.Create(membershipId, amount, method, clock.UtcNow);
            var balance = membership.AgreedPrice - await payments.SumAsync(membershipId, token);
            if (amount > balance)
                throw new DomainException("payment.exceeds_balance");

            payments.Add(created);
            await unitOfWork.SaveChangesAsync(token);
            return created;
        }, ct);

        return new PaymentDto(payment.Id, payment.MembershipId, payment.Amount, payment.Method, payment.PaidAt);
    }

    public async Task<decimal> GetBalanceAsync(long membershipId, CancellationToken ct)
    {
        var membership = await memberships.GetAsync(membershipId, ct)
            ?? throw new DomainException("payment.membership_not_found");
        return membership.AgreedPrice - await payments.SumAsync(membershipId, ct);
    }

    public async Task<IReadOnlyList<PaymentDto>> ListAsync(long membershipId, CancellationToken ct) =>
        (await payments.ListAsync(membershipId, ct))
            .Select(payment => new PaymentDto(payment.Id, payment.MembershipId, payment.Amount, payment.Method, payment.PaidAt))
            .ToArray();
}
