using GymCore.Application.Abstractions;
using GymCore.Domain.Common;
using GymCore.Domain.Memberships;

namespace GymCore.Application.Memberships;

public sealed class PlanService(IPlanRepository plans, IUnitOfWork unitOfWork, IClock clock)
{
    public Task<PlanDto> CreateAsync(PlanInput input, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(input);
        var plan = MembershipPlan.Create(input.Name, input.DurationDays, input.Price, clock.UtcNow);

        return unitOfWork.ExecuteAsync(async token =>
        {
            if (await plans.NameExistsAsync(plan.Name, null, token))
                throw new DomainException("plan.name.duplicate");
            plans.Add(plan);
            await unitOfWork.SaveChangesAsync(token);
            return ToDto(plan);
        }, ct);
    }

    public Task<PlanDto> UpdateAsync(long id, PlanInput input, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(input);
        var replacement = MembershipPlan.Create(input.Name, input.DurationDays, input.Price, clock.UtcNow);

        return unitOfWork.ExecuteAsync(async token =>
        {
            await unitOfWork.LockPlanAsync(id, token);
            var plan = await plans.GetAsync(id, token) ?? throw new DomainException("plan.not_found");
            if (await plans.NameExistsAsync(replacement.Name, id, token))
                throw new DomainException("plan.name.duplicate");
            plan.Update(replacement.Name, replacement.DurationDays, replacement.Price);
            await unitOfWork.SaveChangesAsync(token);
            return ToDto(plan);
        }, ct);
    }

    public async Task<IReadOnlyList<PlanDto>> ListAsync(CancellationToken ct)
    {
        var result = await plans.ListAsync(ct);
        return result.Select(ToDto).ToArray();
    }

    public Task DeactivateAsync(long id, CancellationToken ct) => MutateAsync(async token =>
    {
        await unitOfWork.LockPlanAsync(id, token);
        var plan = await plans.GetAsync(id, token) ?? throw new DomainException("plan.not_found");
        plan.Deactivate();
        return true;
    }, ct);

    public Task DeleteAsync(long id, CancellationToken ct) => MutateAsync(async token =>
    {
        await unitOfWork.LockPlanAsync(id, token);
        var plan = await plans.GetAsync(id, token) ?? throw new DomainException("plan.not_found");
        if (await plans.HasHistoryAsync(id, token))
            throw new DomainException("plan.has_history");
        plans.Remove(plan);
        return true;
    }, ct);

    private Task MutateAsync(Func<CancellationToken, Task<bool>> operation, CancellationToken ct) =>
        unitOfWork.ExecuteAsync(operation, ct);

    private static PlanDto ToDto(MembershipPlan plan) =>
        new(plan.Id, plan.Name, plan.DurationDays, plan.Price, plan.IsActive);
}
