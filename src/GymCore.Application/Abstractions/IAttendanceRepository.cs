using GymCore.Application.Attendance;
using GymCore.Domain.Attendance;

namespace GymCore.Application.Abstractions;

public interface IAttendanceRepository
{
    Task<CheckIn?> FindOpenByMemberAsync(long memberId, CancellationToken ct);
    Task<bool> HasVisitsAsync(long membershipId, CancellationToken ct);
    Task<IReadOnlyList<VisitDto>> ListDtosAsync(long? memberId, CancellationToken ct);
    Task<VisitDto?> GetDtoAsync(long visitId, CancellationToken ct);
    void Add(CheckIn checkIn);
}
