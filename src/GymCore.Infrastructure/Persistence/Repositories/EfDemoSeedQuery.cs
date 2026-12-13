using GymCore.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace GymCore.Infrastructure.Persistence.Repositories;

public sealed class EfDemoSeedQuery(GymCoreDbContext db) : IDemoSeedQuery
{
    public async Task<DemoSeedState> GetStateAsync(CancellationToken ct) => new(
        db.Database.GetDbConnection().Database,
        await db.Members.LongCountAsync(ct),
        await db.MembershipPlans.LongCountAsync(ct),
        await db.Memberships.LongCountAsync(ct),
        await db.Payments.LongCountAsync(ct),
        await db.CheckIns.LongCountAsync(ct));
}
