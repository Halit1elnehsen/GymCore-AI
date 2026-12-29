using GymCore.Application.Abstractions;
using GymCore.Domain.Common;
using GymCore.Domain.Memberships;

namespace GymCore.Application.Memberships;

public sealed class MembershipService(
    IMemberRepository members,
    IPlanRepository plans,
    IMembershipRepository memberships,
    IPaymentRepository payments,
    IAttendanceRepository attendance,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public Task<MembershipDto> SellAsync(long memberId, long planId, DateOnly startDate, CancellationToken ct) =>
        unitOfWork.ExecuteAsync(async token =>
        {
            await unitOfWork.LockMemberAsync(memberId, token);
            var member = await members.GetAsync(memberId, token) ?? throw new DomainException("member.not_found");
            if (!member.IsActive)
                throw new DomainException("membership.member_inactive");
            if (startDate < clock.Today)
                throw new DomainException("membership.start_in_past");

            await unitOfWork.LockPlanAsync(planId, token);
            var plan = await plans.GetAsync(planId, token) ?? throw new DomainException("plan.not_found");
            if (!plan.IsActive)
                throw new DomainException("membership.plan_inactive");

            var membership = Membership.Create(
                member.Id,
                plan.Id,
                plan.Name,
                plan.DurationDays,
                plan.Price,
                startDate,
                clock.UtcNow);

            var existing = await memberships.ListByMemberAsync(memberId, token);
            if (existing.Any(item => item.CancelledAt is null && item.Overlaps(membership.StartDate, membership.EndDateExclusive)))
                throw new DomainException("membership.overlap");

            memberships.Add(membership);
            await unitOfWork.SaveChangesAsync(token);
            return await memberships.GetDtoAsync(membership.Id, token)
                ?? throw new InvalidOperationException("The persisted membership could not be read back.");
        }, ct);

    public async Task<IReadOnlyList<MembershipDto>> ListAsync(long? memberId, CancellationToken ct) =>
        await memberships.ListDtosAsync(memberId, ct);

    public async Task<MembershipDto?> GetAsync(long id, CancellationToken ct) =>
        await memberships.GetDtoAsync(id, ct);

    public Task CancelAsync(long membershipId, CancellationToken ct) => unitOfWork.ExecuteAsync(async token =>
    {
        var memberId = await memberships.GetMemberIdAsync(membershipId, token)
            ?? throw new DomainException("membership.not_found");
        await unitOfWork.LockMemberAsync(memberId, token);
        var membership = await memberships.GetAsync(membershipId, token)
            ?? throw new DomainException("membership.not_found");

        if (membership.CancelledAt is not null)
            throw new DomainException("membership.already_cancelled");
        if (membership.StartDate <= clock.Today)
            throw new DomainException("membership.already_started");
        if (await payments.HasPaymentsAsync(membershipId, token))
            throw new DomainException("membership.has_payments");
        if (await attendance.HasVisitsAsync(membershipId, token))
            throw new DomainException("membership.has_visits");

        membership.Cancel(clock.UtcNow);
        return true;
    }, ct);

    public Task FreezeAsync(long id, DateOnly start, DateOnly end, string reason, CancellationToken ct) =>
        unitOfWork.ExecuteAsync(async token =>
        {
            var memberId = await memberships.GetMemberIdAsync(id, token)
                ?? throw new DomainException("membership.not_found");
            await unitOfWork.LockMemberAsync(memberId, token);
            var member = await members.GetAsync(memberId, token) ?? throw new DomainException("member.not_found");
            if (!member.IsActive) throw new DomainException("membership.member_inactive");
            if (await attendance.FindOpenByMemberAsync(memberId, token) is not null)
                throw new DomainException("freeze.open_visit");
            var item = await memberships.GetAsync(id, token) ?? throw new DomainException("membership.not_found");
            var proposedEnd = item.PreviewFreezeEnd(start, end, reason, clock.Today, clock.UtcNow);
            if ((await memberships.ListByMemberAsync(memberId, token))
                .Any(other => other.Id != id && other.CancelledAt is null && other.Overlaps(item.StartDate, proposedEnd)))
                throw new DomainException("membership.overlap");
            item.Freeze(start, end, reason, clock.Today, clock.UtcNow);
            return true;
        }, ct);

    public Task ReleaseFreezeAsync(long id, CancellationToken ct) => unitOfWork.ExecuteAsync(async token =>
    {
        var memberId = await memberships.GetMemberIdAsync(id, token)
            ?? throw new DomainException("membership.not_found");
        await unitOfWork.LockMemberAsync(memberId, token);
        var item = await memberships.GetAsync(id, token) ?? throw new DomainException("membership.not_found");
        item.ReleaseFreeze(clock.Today);
        return true;
    }, ct);

    public async Task<IReadOnlyList<MembershipFreezeDto>> GetFreezeHistoryAsync(long id, CancellationToken ct)
    {
        var item = await memberships.GetAsync(id, ct) ?? throw new DomainException("membership.not_found");
        return item.Freezes.OrderByDescending(f => f.CreatedAt)
            .Select(f => new MembershipFreezeDto(f.StartDate, f.EndDateExclusive, f.Reason, f.ReleasedOn, f.ExtensionDays)).ToArray();
    }

    public async Task<DateOnly> GetRenewalSuggestionAsync(long memberId, CancellationToken ct)
    {
        if (await members.GetAsync(memberId, ct) is null)
            throw new DomainException("member.not_found");

        var lastEnd = (await memberships.ListByMemberAsync(memberId, ct))
            .Where(item => item.CancelledAt is null)
            .Select(item => (DateOnly?)item.EndDateExclusive)
            .Max();
        return lastEnd is { } end && end > clock.Today ? end : clock.Today;
    }
}
