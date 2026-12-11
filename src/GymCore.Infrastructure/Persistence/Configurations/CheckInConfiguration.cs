using GymCore.Domain.Attendance;
using GymCore.Domain.Memberships;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GymCore.Infrastructure.Persistence.Configurations;

public sealed class CheckInConfiguration : IEntityTypeConfiguration<CheckIn>
{
    public void Configure(EntityTypeBuilder<CheckIn> builder)
    {
        builder.ToTable("check_ins", table => table.HasCheckConstraint(
            "ck_check_ins_checkout_after_checkin", "check_out_at IS NULL OR check_out_at >= check_in_at"));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").UseIdentityByDefaultColumn();
        builder.Property(x => x.MembershipId).HasColumnName("membership_id").IsRequired();
        builder.Property(x => x.CheckInAt).HasColumnName("check_in_at").HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(x => x.CheckOutAt).HasColumnName("check_out_at").HasColumnType("timestamp with time zone");
        builder.HasOne<Membership>().WithMany().HasForeignKey(x => x.MembershipId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.MembershipId).HasDatabaseName("ix_check_ins_membership_id");
        builder.HasIndex(x => x.MembershipId).IsUnique().HasFilter("check_out_at IS NULL").HasDatabaseName("ux_check_ins_open_membership");
        builder.HasIndex(x => x.CheckInAt).HasDatabaseName("ix_check_ins_check_in_at");
    }
}
