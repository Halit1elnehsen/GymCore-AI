using GymCore.Application.Abstractions;
using GymCore.Domain.Common;
using GymCore.Domain.Members;

namespace GymCore.Application.Members;

public sealed class MemberService(
    IMemberRepository members,
    IAttendanceRepository attendance,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public Task<MemberDto> CreateAsync(MemberInput input, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(input);
        var member = Member.Create(input.FullName, input.Phone, input.Email, clock.UtcNow);

        return unitOfWork.ExecuteAsync(async token =>
        {
            members.Add(member);
            await unitOfWork.SaveChangesAsync(token);
            return ToDto(member);
        }, ct);
    }

    public Task<MemberDto> UpdateAsync(long id, MemberInput input, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(input);
        return unitOfWork.ExecuteAsync(async token =>
        {
            await unitOfWork.LockMemberAsync(id, token);
            var member = await members.GetAsync(id, token) ?? throw new DomainException("member.not_found");
            member.UpdateContact(input.FullName, input.Phone, input.Email);
            await unitOfWork.SaveChangesAsync(token);
            return ToDto(member);
        }, ct);
    }

    public async Task<IReadOnlyList<MemberDto>> ListAsync(string? search, CancellationToken ct, MemberStatusFilter filter = MemberStatusFilter.All)
    {
        if (!Enum.IsDefined(filter)) throw new ArgumentOutOfRangeException(nameof(filter));
        var result = await members.ListAsync(search, ct);
        return result.Where(member => filter == MemberStatusFilter.All ||
            member.IsActive == (filter == MemberStatusFilter.Active)).Select(ToDto).ToArray();
    }

    public Task DeactivateAsync(long id, CancellationToken ct) => MutateAsync(async token =>
    {
        await unitOfWork.LockMemberAsync(id, token);
        var member = await members.GetAsync(id, token) ?? throw new DomainException("member.not_found");
        if (!member.IsActive) throw new DomainException("member.already_inactive");
        if (await attendance.FindOpenByMemberAsync(id, token) is not null)
            throw new DomainException("member.open_visit");
        member.Deactivate();
        return true;
    }, ct);

    public Task ActivateAsync(long id, CancellationToken ct) => MutateAsync(async token =>
    {
        await unitOfWork.LockMemberAsync(id, token);
        var member = await members.GetAsync(id, token) ?? throw new DomainException("member.not_found");
        if (member.IsActive) throw new DomainException("member.already_active");
        member.Activate();
        return true;
    }, ct);

    public Task<bool> HasHistoryAsync(long id, CancellationToken ct) => members.HasHistoryAsync(id, ct);

    public Task DeleteAsync(long id, CancellationToken ct) => MutateAsync(async token =>
    {
        await unitOfWork.LockMemberAsync(id, token);
        var member = await members.GetAsync(id, token) ?? throw new DomainException("member.not_found");
        if (await members.HasHistoryAsync(id, token))
            throw new DomainException("member.has_history");
        members.Remove(member);
        return true;
    }, ct);

    private Task MutateAsync(Func<CancellationToken, Task<bool>> operation, CancellationToken ct) =>
        unitOfWork.ExecuteAsync(operation, ct);

    private static MemberDto ToDto(Member member) =>
        new(member.Id, member.FullName, member.Phone, member.Email, member.IsActive);
}
