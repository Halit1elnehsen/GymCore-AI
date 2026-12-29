using GymCore.Domain.Memberships;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace GymCore.Infrastructure.Persistence.Configurations;
public sealed class MembershipFreezeConfiguration : IEntityTypeConfiguration<MembershipFreeze>
{
    public void Configure(EntityTypeBuilder<MembershipFreeze> builder)
    {
        builder.ToTable("membership_freezes", table =>
        {
            table.HasCheckConstraint("ck_freezes_dates", "end_date_exclusive > start_date");
            table.HasCheckConstraint("ck_freezes_reason", "length(btrim(reason)) BETWEEN 1 AND 300");
            table.HasCheckConstraint("ck_freezes_release", "released_on IS NULL OR released_on < end_date_exclusive");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").UseIdentityByDefaultColumn();
        builder.Property(x => x.MembershipId).HasColumnName("membership_id");
        builder.Property(x => x.StartDate).HasColumnName("start_date").HasColumnType("date");
        builder.Property(x => x.EndDateExclusive).HasColumnName("end_date_exclusive").HasColumnType("date");
        builder.Property(x => x.Reason).HasColumnName("reason").HasMaxLength(300).IsRequired();
        builder.Property(x => x.CreatedAt).HasColumnName("created_at");
        builder.Property(x => x.ReleasedOn).HasColumnName("released_on").HasColumnType("date");
        builder.Ignore(x => x.ExtensionDays);
        builder.HasIndex(x => new { x.MembershipId, x.StartDate, x.EndDateExclusive }).HasDatabaseName("ix_freezes_membership_dates");
    }
}
