using GymCore.Domain.Payments;

namespace GymCore.Application.Payments;

public sealed record PaymentDto(long Id, long MembershipId, decimal Amount, PaymentMethod Method, DateTimeOffset PaidAt);
