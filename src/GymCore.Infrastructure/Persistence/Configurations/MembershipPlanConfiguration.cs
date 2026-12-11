using GymCore.Domain.Memberships;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GymCore.Infrastructure.Persistence.Configurations;

public sealed class MembershipPlanConfiguration : IEntityTypeConfiguration<MembershipPlan>
{
    public void Configure(EntityTypeBuilder<MembershipPlan> builder)
    {
        builder.ToTable("membership_plans", table =>
        {
            table.HasCheckConstraint("ck_membership_plans_name_not_empty", "length(btrim(name)) > 0");
            table.HasCheckConstraint("ck_membership_plans_duration_days", "duration_days BETWEEN 1 AND 3650");
            table.HasCheckConstraint("ck_membership_plans_price_nonnegative", "price >= 0");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").UseIdentityByDefaultColumn();
        builder.Property(x => x.Name).HasColumnName("name").HasMaxLength(80).IsRequired();
        builder.Property(x => x.DurationDays).HasColumnName("duration_days").IsRequired();
        builder.Property(x => x.Price).HasColumnName("price").HasPrecision(12, 2).IsRequired();
        builder.Property(x => x.IsActive).HasColumnName("is_active").IsRequired();
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired();
    }
}
