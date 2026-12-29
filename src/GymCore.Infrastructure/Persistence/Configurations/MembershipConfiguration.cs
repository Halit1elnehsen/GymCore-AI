using GymCore.Domain.Members;
using GymCore.Domain.Memberships;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GymCore.Infrastructure.Persistence.Configurations;

public sealed class MembershipConfiguration : IEntityTypeConfiguration<Membership>
{
    public void Configure(EntityTypeBuilder<Membership> builder)
    {
        builder.ToTable("memberships", table =>
        {
            table.HasCheckConstraint("ck_memberships_plan_name_not_empty", "length(btrim(plan_name_snapshot)) > 0");
            table.HasCheckConstraint("ck_memberships_end_after_start", "end_date_exclusive > start_date");
            table.HasCheckConstraint("ck_memberships_agreed_price_nonnegative", "agreed_price >= 0");
        });
        builder.HasMany(x => x.Freezes).WithOne().HasForeignKey(x => x.MembershipId).OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(x => x.Freezes).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").UseIdentityByDefaultColumn();
        builder.Property(x => x.MemberId).HasColumnName("member_id").IsRequired();
        builder.Property(x => x.PlanId).HasColumnName("plan_id").IsRequired();
        builder.Property(x => x.PlanNameSnapshot).HasColumnName("plan_name_snapshot").HasMaxLength(80).IsRequired();
        builder.Property(x => x.StartDate).HasColumnName("start_date").HasColumnType("date").IsRequired();
        builder.Property(x => x.EndDateExclusive).HasColumnName("end_date_exclusive").HasColumnType("date").IsRequired();
        builder.Property(x => x.AgreedPrice).HasColumnName("agreed_price").HasPrecision(12, 2).IsRequired();
        builder.Property(x => x.CancelledAt).HasColumnName("cancelled_at").HasColumnType("timestamp with time zone");
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired();
        builder.HasOne<Member>().WithMany().HasForeignKey(x => x.MemberId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<MembershipPlan>().WithMany().HasForeignKey(x => x.PlanId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.MemberId, x.StartDate, x.EndDateExclusive }).HasDatabaseName("ix_memberships_member_dates");
        builder.HasIndex(x => x.EndDateExclusive).HasDatabaseName("ix_memberships_end_date_exclusive");
        builder.HasIndex(x => x.PlanId).HasDatabaseName("ix_memberships_plan_id");
    }
}
