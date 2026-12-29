using GymCore.Application.Abstractions;
using GymCore.Domain.Attendance;
using GymCore.Domain.Common;

namespace GymCore.Application.Attendance;

public sealed class AttendanceService(
    IMemberRepository members,
    IMembershipRepository memberships,
    IAttendanceRepository attendance,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public Task<VisitDto> CheckInAsync(long memberId, CancellationToken ct) =>
        unitOfWork.ExecuteAsync(async token =>
        {
            await unitOfWork.LockMemberAsync(memberId, token);
            var member = await members.GetAsync(memberId, token)
                ?? throw new DomainException("member.not_found");
            if (!member.IsActive)
                throw new DomainException("attendance.member_inactive");
            if (await attendance.FindOpenByMemberAsync(memberId, token) is not null)
                throw new DomainException("attendance.open_visit");

            var entries = await memberships.ListByMemberAsync(memberId, token);
            if (entries.Any(m => m.CancelledAt is null && m.IsFrozenOn(clock.Today)))
                throw new DomainException("attendance.membership_frozen");
            var validMemberships = entries
                .Where(membership => membership.IsValidOn(clock.Today))
                .ToArray();
            if (validMemberships.Length != 1)
                throw new DomainException("attendance.membership_required");

            var checkIn = CheckIn.Create(validMemberships[0].Id, clock.UtcNow);
            attendance.Add(checkIn);
            await unitOfWork.SaveChangesAsync(token);
            return await attendance.GetDtoAsync(checkIn.Id, token)
                ?? throw new InvalidOperationException("The persisted visit could not be read back.");
        }, ct);

    public Task<VisitDto> CheckOutAsync(long memberId, CancellationToken ct) =>
        unitOfWork.ExecuteAsync(async token =>
        {
            await unitOfWork.LockMemberAsync(memberId, token);
            var member = await members.GetAsync(memberId, token)
                ?? throw new DomainException("member.not_found");
            var openVisit = await attendance.FindOpenByMemberAsync(member.Id, token)
                ?? throw new DomainException("attendance.no_open_visit");

            openVisit.Close(clock.UtcNow);
            await unitOfWork.SaveChangesAsync(token);
            return await attendance.GetDtoAsync(openVisit.Id, token)
                ?? throw new InvalidOperationException("The persisted visit could not be read back.");
        }, ct);

    public async Task<IReadOnlyList<VisitDto>> ListAsync(long? memberId, CancellationToken ct) =>
        await attendance.ListDtosAsync(memberId, ct);
}
