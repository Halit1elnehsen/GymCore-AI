using GymCore.Application.Abstractions;
using GymCore.Domain.Memberships;
using Microsoft.EntityFrameworkCore;

namespace GymCore.Infrastructure.Persistence.Repositories;

public sealed class EfPlanRepository(GymCoreDbContext dbContext) : IPlanRepository
{
    public Task<MembershipPlan?> GetAsync(long id, CancellationToken ct) =>
        dbContext.MembershipPlans.SingleOrDefaultAsync(plan => plan.Id == id, ct);

    public async Task<IReadOnlyList<MembershipPlan>> ListAsync(CancellationToken ct) =>
        await dbContext.MembershipPlans.AsNoTracking()
            .OrderBy(plan => plan.Name)
            .ThenBy(plan => plan.Id)
            .ToListAsync(ct);

    public Task<bool> NameExistsAsync(string name, long? excludingId, CancellationToken ct)
    {
        var escapedName = name.Trim()
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);

        return dbContext.MembershipPlans.AnyAsync(plan =>
            (!excludingId.HasValue || plan.Id != excludingId.Value) &&
            EF.Functions.ILike(plan.Name, escapedName, "\\"), ct);
    }

    public Task<bool> HasHistoryAsync(long planId, CancellationToken ct) =>
        dbContext.Memberships.AnyAsync(membership => membership.PlanId == planId, ct);

    public void Add(MembershipPlan plan) => dbContext.MembershipPlans.Add(plan);

    public void Remove(MembershipPlan plan) => dbContext.MembershipPlans.Remove(plan);
}
