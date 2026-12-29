using GymCore.Domain.Attendance;
using GymCore.Domain.Members;
using GymCore.Domain.Memberships;
using GymCore.Domain.Payments;
using Microsoft.EntityFrameworkCore;

namespace GymCore.Infrastructure.Persistence;

public sealed class GymCoreDbContext(DbContextOptions<GymCoreDbContext> options) : DbContext(options)
{
    public DbSet<Member> Members => Set<Member>();
    public DbSet<MembershipPlan> MembershipPlans => Set<MembershipPlan>();
    public DbSet<Membership> Memberships => Set<Membership>();
    public DbSet<MembershipFreeze> MembershipFreezes => Set<MembershipFreeze>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<CheckIn> CheckIns => Set<CheckIn>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(GymCoreDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
