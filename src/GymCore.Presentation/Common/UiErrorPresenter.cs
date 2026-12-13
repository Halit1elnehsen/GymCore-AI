using DevExpress.XtraEditors;
using GymCore.Domain.Common;

namespace GymCore.Presentation.Common;

internal static class UiErrorPresenter
{
    private static readonly IReadOnlyDictionary<string, string> Messages = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["member.full_name.invalid"] = "Error.MemberFullNameInvalid",
        ["member.phone.invalid"] = "Error.MemberPhoneInvalid",
        ["member.email.invalid"] = "Error.MemberEmailInvalid",
        ["member.not_found"] = "Error.MemberNotFound",
        ["member.has_history"] = "Error.MemberHasHistory",
        ["member.open_visit"] = "Error.MemberOpenVisit",
        ["plan.name.invalid"] = "Error.PlanNameInvalid",
        ["plan.name.duplicate"] = "Error.PlanNameDuplicate",
        ["plan.not_found"] = "Error.PlanNotFound",
        ["plan.has_history"] = "Error.PlanHasHistory",
        ["plan.duration.invalid"] = "Error.PlanDurationInvalid",
        ["plan.price.invalid"] = "Error.PlanPriceInvalid",
        ["membership.reference.invalid"] = "Error.MembershipReferenceInvalid",
        ["membership.member_inactive"] = "Error.MembershipMemberInactive",
        ["membership.plan_inactive"] = "Error.MembershipPlanInactive",
        ["membership.start_in_past"] = "Error.MembershipStartInPast",
        ["membership.overlap"] = "Error.MembershipOverlap",
        ["membership.not_found"] = "Error.MembershipNotFound",
        ["membership.already_cancelled"] = "Error.MembershipAlreadyCancelled",
        ["membership.already_started"] = "Error.MembershipAlreadyStarted",
        ["membership.has_payments"] = "Error.MembershipHasPayments",
        ["membership.has_visits"] = "Error.MembershipHasVisits",
        ["membership.plan_name.invalid"] = "Error.MembershipPlanNameInvalid",
        ["membership.duration.invalid"] = "Error.MembershipDurationInvalid",
        ["membership.price.invalid"] = "Error.MembershipPriceInvalid",
        ["membership.end_date.invalid"] = "Error.MembershipEndDateInvalid",
        ["payment.membership_not_found"] = "Error.PaymentMembershipNotFound",
        ["payment.membership_cancelled"] = "Error.PaymentMembershipCancelled",
        ["payment.amount.invalid"] = "Error.PaymentAmountInvalid",
        ["payment.method.invalid"] = "Error.PaymentMethodInvalid",
        ["payment.exceeds_balance"] = "Error.PaymentExceedsBalance",
        ["attendance.member_inactive"] = "Error.AttendanceMemberInactive",
        ["attendance.membership_required"] = "Error.AttendanceMembershipRequired",
        ["attendance.open_visit"] = "Error.AttendanceOpenVisit",
        ["attendance.no_open_visit"] = "Error.AttendanceNoOpenVisit",
        ["check_in.checkout_before_checkin"] = "Error.CheckOutBeforeCheckIn"
    };

    public static void Show(IWin32Window owner, Exception exception)
    {
        if (exception is OperationCanceledException)
            return;

        var message = exception is DomainException domain && Messages.TryGetValue(domain.MessageKey, out var resourceKey)
            ? UiText.Get(resourceKey)
            : exception is DomainException ? UiText.Get("Common.GenericDomainError") : UiText.Get("Common.GenericError");

        XtraMessageBox.Show(owner, message, UiText.Get("App.Name"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }
}
