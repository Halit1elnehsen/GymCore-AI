using DevExpress.XtraEditors;
using GymCore.Domain.Common;

namespace GymCore.Presentation.Common;

internal static class UiErrorPresenter
{
    private static readonly IReadOnlyDictionary<string, string> Messages = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["member.full_name.invalid"] = "Üye adı 1–120 karakter olmalıdır.",
        ["member.phone.invalid"] = "Telefon numarası geçerli değil.",
        ["member.email.invalid"] = "E-posta adresi geçerli değil.",
        ["member.not_found"] = "Üye kaydı bulunamadı.",
        ["member.has_history"] = "Geçmiş kaydı bulunan üye silinemez. Üyeyi pasifleştirebilirsiniz.",
        ["member.open_visit"] = "Üyenin açık ziyareti var. Önce çıkış işlemini yapın.",
        ["plan.name.invalid"] = "Paket adı 1–80 karakter olmalıdır.",
        ["plan.name.duplicate"] = "Bu paket adı zaten kullanılıyor.",
        ["plan.not_found"] = "Paket kaydı bulunamadı.",
        ["plan.has_history"] = "Geçmiş üyeliği bulunan paket silinemez. Paketi pasifleştirebilirsiniz.",
        ["plan.duration.invalid"] = "Paket süresi 1–3650 gün arasında olmalıdır.",
        ["plan.price.invalid"] = "Paket fiyatı geçerli, sıfır veya pozitif bir tutar olmalıdır.",
        ["membership.reference.invalid"] = "Üye ve paket seçilmelidir.",
        ["membership.member_inactive"] = "Pasif üyeye yeni üyelik satılamaz.",
        ["membership.plan_inactive"] = "Pasif paketle üyelik satılamaz.",
        ["membership.start_in_past"] = "Üyelik başlangıcı bugünden önce olamaz.",
        ["membership.overlap"] = "Bu tarih aralığında üyeye ait başka bir üyelik var.",
        ["membership.not_found"] = "Üyelik kaydı bulunamadı.",
        ["membership.already_cancelled"] = "Üyelik zaten iptal edilmiş.",
        ["membership.already_started"] = "Başlamış üyelik iptal edilemez.",
        ["membership.has_payments"] = "Ödeme kaydı bulunan üyelik iptal edilemez.",
        ["membership.has_visits"] = "Ziyaret kaydı bulunan üyelik iptal edilemez.",
        ["membership.plan_name.invalid"] = "Paket adı üyelik kaydı için geçerli değil.",
        ["membership.duration.invalid"] = "Paket süresi geçerli değil.",
        ["membership.price.invalid"] = "Paket fiyatı geçerli değil.",
        ["membership.end_date.invalid"] = "Üyelik bitiş tarihi hesaplanamadı.",
        ["payment.membership_not_found"] = "Üyelik kaydı bulunamadı.",
        ["payment.membership_cancelled"] = "İptal edilmiş üyeliğe ödeme kaydedilemez.",
        ["payment.amount.invalid"] = "Ödeme tutarı sıfırdan büyük ve en fazla iki ondalık basamaklı olmalıdır.",
        ["payment.method.invalid"] = "Desteklenmeyen ödeme yöntemi.",
        ["payment.exceeds_balance"] = "Ödeme tutarı kalan bakiyeden fazla olamaz.",
        ["attendance.member_inactive"] = "Pasif üye için giriş kaydı oluşturulamaz.",
        ["attendance.membership_required"] = "Bugün geçerli üyeliği bulunan üye giriş yapabilir.",
        ["attendance.open_visit"] = "Üyenin zaten açık bir ziyareti var.",
        ["attendance.no_open_visit"] = "Kapatılacak açık ziyaret bulunamadı.",
        ["check_in.checkout_before_checkin"] = "Çıkış zamanı giriş zamanından önce olamaz."
    };

    public static void Show(IWin32Window owner, Exception exception)
    {
        var message = exception is DomainException domain && Messages.TryGetValue(domain.MessageKey, out var translated)
            ? translated
            : exception is DomainException ? "İşlem iş kuralları nedeniyle tamamlanamadı." : "İşlem tamamlanamadı. Bağlantıyı kontrol edip tekrar deneyin.";

        XtraMessageBox.Show(owner, message, "GymCore AI", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }
}
