using GymCore.Domain.Attendance;
using GymCore.Domain.Members;
using GymCore.Domain.Memberships;
using GymCore.Domain.Payments;
using GymCore.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace GymCore.IntegrationTests;

[Collection(PostgresCollection.Name)]
public sealed class SchemaTests(PostgresFixture fixture)
{
    private static readonly DateTimeOffset UtcNow = new(2026, 12, 11, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task MigrationCreatesFiveBusinessTables()
    {
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            "SELECT count(*) FROM information_schema.tables WHERE table_schema = 'public' AND table_name = ANY (@names)",
            connection);
        command.Parameters.AddWithValue("names", new[] { "members", "membership_plans", "memberships", "payments", "check_ins" });

        var count = Convert.ToInt32(await command.ExecuteScalarAsync());

        Assert.Equal(5, count);
    }

    [Fact]
    public async Task ForeignKeyRejectsMissingMember()
    {
        await using var db = fixture.CreateContext();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var plan = MembershipPlan.Create("FK test", 30, 100m, UtcNow);
        db.MembershipPlans.Add(plan);
        await db.SaveChangesAsync();

        var error = await Assert.ThrowsAsync<PostgresException>(() => db.Database.ExecuteSqlRawAsync(
            "INSERT INTO memberships (member_id, plan_id, plan_name_snapshot, start_date, end_date_exclusive, agreed_price, created_at) VALUES ({0}, {1}, {2}, {3}, {4}, {5}, {6})",
            long.MaxValue,
            plan.Id,
            plan.Name,
            new DateOnly(2026, 12, 11),
            new DateOnly(2027, 1, 10),
            100m,
            UtcNow));

        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, error.SqlState);
        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task PlanNameCaseInsensitiveUnique()
    {
        await using var db = fixture.CreateContext();
        await using var transaction = await db.Database.BeginTransactionAsync();
        db.MembershipPlans.Add(MembershipPlan.Create("Aylık", 30, 100m, UtcNow));
        await db.SaveChangesAsync();
        db.MembershipPlans.Add(MembershipPlan.Create("AYLIK", 30, 100m, UtcNow));

        var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());

        Assert.Equal(PostgresErrorCodes.UniqueViolation, Assert.IsType<PostgresException>(error.InnerException).SqlState);
        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task PaymentRejectsZeroAtDatabase()
    {
        await using var db = fixture.CreateContext();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var membership = await AddMembershipAsync(db);

        var error = await Assert.ThrowsAsync<PostgresException>(() => db.Database.ExecuteSqlRawAsync(
            "INSERT INTO payments (membership_id, amount, method, paid_at) VALUES ({0}, {1}, {2}, {3})",
            membership.Id,
            0m,
            "Cash",
            UtcNow));

        Assert.Equal(PostgresErrorCodes.CheckViolation, error.SqlState);
        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task PaymentRejectsUnsupportedMethodAtDatabase()
    {
        await using var db = fixture.CreateContext();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var membership = await AddMembershipAsync(db);

        var error = await Assert.ThrowsAsync<PostgresException>(() => db.Database.ExecuteSqlRawAsync(
            "INSERT INTO payments (membership_id, amount, method, paid_at) VALUES ({0}, {1}, {2}, {3})",
            membership.Id,
            1m,
            "Crypto",
            UtcNow));

        Assert.Equal(PostgresErrorCodes.CheckViolation, error.SqlState);
        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task VisitRejectsSecondOpenVisitForMembership()
    {
        await using var db = fixture.CreateContext();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var membership = await AddMembershipAsync(db);
        db.CheckIns.Add(CheckIn.Create(membership.Id, UtcNow));
        db.CheckIns.Add(CheckIn.Create(membership.Id, UtcNow.AddMinutes(1)));

        var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());

        Assert.Equal(PostgresErrorCodes.UniqueViolation, Assert.IsType<PostgresException>(error.InnerException).SqlState);
        await transaction.RollbackAsync();
    }

    private static async Task<Membership> AddMembershipAsync(GymCoreDbContext db)
    {
        var member = Member.Create("Schema Test Member", null, null, UtcNow);
        var plan = MembershipPlan.Create("Schema Test Plan", 30, 100m, UtcNow);
        db.Members.Add(member);
        db.MembershipPlans.Add(plan);
        await db.SaveChangesAsync();

        var membership = Membership.Create(member.Id, plan.Id, plan.Name, plan.DurationDays, plan.Price,
            new DateOnly(2026, 12, 11), UtcNow);
        db.Memberships.Add(membership);
        await db.SaveChangesAsync();
        return membership;
    }
}
