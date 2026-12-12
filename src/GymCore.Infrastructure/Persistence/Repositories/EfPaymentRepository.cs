using GymCore.Application.Abstractions;
using GymCore.Domain.Payments;
using Microsoft.EntityFrameworkCore;

namespace GymCore.Infrastructure.Persistence.Repositories;

public sealed class EfPaymentRepository(GymCoreDbContext dbContext) : IPaymentRepository
{
    public async Task<decimal> SumAsync(long membershipId, CancellationToken ct) =>
        await dbContext.Payments.Where(payment => payment.MembershipId == membershipId)
            .Select(payment => (decimal?)payment.Amount)
            .SumAsync(ct) ?? 0m;

    public Task<bool> HasPaymentsAsync(long membershipId, CancellationToken ct) =>
        dbContext.Payments.AnyAsync(payment => payment.MembershipId == membershipId, ct);

    public async Task<IReadOnlyList<Payment>> ListAsync(long membershipId, CancellationToken ct) =>
        await dbContext.Payments.AsNoTracking()
            .Where(payment => payment.MembershipId == membershipId)
            .OrderByDescending(payment => payment.PaidAt)
            .ThenByDescending(payment => payment.Id)
            .ToListAsync(ct);

    public void Add(Payment payment) => dbContext.Payments.Add(payment);
}
