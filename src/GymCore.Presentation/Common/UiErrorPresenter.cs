using GymCore.Application.Analytics;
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

        var analysisMessage = exception switch {
            AnalysisProviderException e => e.Kind switch {
                AnalysisErrorKind.Authentication => "Gemini erişimi doğrulanamadı. Yerel API anahtarını kontrol edin.",
                AnalysisErrorKind.RateLimit => "Gemini istek sınırına ulaşıldı. Bir süre bekleyip yeniden deneyin.",
                AnalysisErrorKind.ServiceUnavailable => "Gemini hizmeti şu anda yoğun. Daha sonra yeniden deneyin.",
                AnalysisErrorKind.Connection => "Gemini bağlantısı kurulamadı. İnternet bağlantısını kontrol edin.",
                _ => "Gemini analizi tamamlanamadı. Daha sonra yeniden deneyin."
            },
            EmptyAnalysisException => "Seçilen dönemde analiz için yeterli veri yok.",
            TimeoutException => "Gemini yanıtı zamanında gelmedi. Yeniden deneyebilirsiniz.",
            InvalidDataException => "Gemini geçerli bir analiz sonucu döndürmedi. Yeniden deneyebilirsiniz.",
            _ => null
        };
        if (analysisMessage is not null) {
            MessageBox.Show(owner,analysisMessage,UiText.Get("App.Name"),MessageBoxButtons.OK,MessageBoxIcon.Warning);
            return;
        }
        string? freezeMessage = exception is DomainException error ? error.MessageKey switch {
            "member.already_inactive" => "Bu üye zaten pasif. Aktifleştir seçeneğini kullanın.",
            "member.already_active" => "Bu üye zaten aktif.",
            "freeze.date.invalid" => "Dondurma başlangıcı geçmişte veya üyelik dışında olamaz. Bitiş başlangıçtan sonra olmalıdır.",
            "freeze.reason.invalid" => "1–300 karakterlik bir dondurma nedeni girin.",
            "freeze.membership.invalid" => "Yalnız şu anda geçerli bir üyelik dondurulabilir.",
            "freeze.already_pending" => "Bu üyeliğin devam eden veya planlanmış bir dondurması var.",
            "freeze.not_pending" => "Kaldırılabilecek devam eden veya planlanmış dondurma yok.",
            "freeze.open_visit" => "Üye şu anda içeride. Dondurmadan önce çıkış kaydı oluşturun.",
            "attendance.membership_frozen" => "Üyelik dondurulmuş. Dondurma bitmeden veya kaldırılmadan giriş yapılamaz.",
            _ => null
        } : null;
        if (freezeMessage is not null) {
            MessageBox.Show(owner,freezeMessage,UiText.Get("App.Name"),MessageBoxButtons.OK,MessageBoxIcon.Warning);
            return;
        }
        var message = exception is DomainException domain && Messages.TryGetValue(domain.MessageKey, out var resourceKey)
            ? UiText.Get(resourceKey)
            : exception is DomainException ? UiText.Get("Common.GenericDomainError") : UiText.Get("Common.GenericError");

        MessageBox.Show(owner, message, UiText.Get("App.Name"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }
}
