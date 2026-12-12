namespace GymCore.Application.Attendance;

public sealed record VisitDto(
    long Id,
    long MembershipId,
    long MemberId,
    string MemberName,
    DateTimeOffset CheckInAt,
    DateTimeOffset? CheckOutAt);
