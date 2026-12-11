using GymCore.Domain.Common;

namespace GymCore.Domain.Attendance;

public sealed class CheckIn
{
    private CheckIn() { }

    public long Id { get; private set; }
    public long MembershipId { get; private set; }
    public DateTimeOffset CheckInAt { get; private set; }
    public DateTimeOffset? CheckOutAt { get; private set; }

    public static CheckIn Create(long membershipId, DateTimeOffset now)
    {
        if (membershipId <= 0)
            throw new DomainException("check_in.membership.invalid");
        return new CheckIn { MembershipId = membershipId, CheckInAt = now.ToUniversalTime() };
    }

    public void Close(DateTimeOffset now)
    {
        var utcNow = now.ToUniversalTime();
        if (CheckOutAt is not null)
            throw new DomainException("check_in.already_closed");
        if (utcNow < CheckInAt)
            throw new DomainException("check_in.checkout_before_checkin");
        CheckOutAt = utcNow;
    }
}
