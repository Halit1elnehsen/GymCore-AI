using GymCore.Domain.Payments;

namespace GymCore.Application.Abstractions;

public interface IPaymentRepository
{
    Task<decimal> SumAsync(long membershipId, CancellationToken ct);
    Task<bool> HasPaymentsAsync(long membershipId, CancellationToken ct);
    Task<IReadOnlyList<Payment>> ListAsync(long membershipId, CancellationToken ct);
    void Add(Payment payment);
}
