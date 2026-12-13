using GymCore.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace GymCore.Infrastructure.Persistence.Repositories;

public sealed class EfDemoSeedQuery(GymCoreDbContext db) : IDemoSeedQuery
{
    public async Task<DemoSeedState> GetStateAsync(CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException("Demo seed validation requires an active transaction.");

        // Boş tablolarda satır kilidi alınamaz. Kontrol ve ekleme bitene dek diğer yazıcılar bekler.
        await db.Database.ExecuteSqlRawAsync(
            "LOCK TABLE members, membership_plans, memberships, payments, check_ins IN SHARE ROW EXCLUSIVE MODE", ct);

        return new DemoSeedState(
            db.Database.GetDbConnection().Database,
            await db.Members.LongCountAsync(ct),
            await db.MembershipPlans.LongCountAsync(ct),
            await db.Memberships.LongCountAsync(ct),
            await db.Payments.LongCountAsync(ct),
            await db.CheckIns.LongCountAsync(ct));
    }
}
