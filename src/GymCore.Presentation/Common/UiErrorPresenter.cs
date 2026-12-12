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
        ["plan.price.invalid"] = "Paket fiyatı geçerli, sıfır veya pozitif bir tutar olmalıdır."
    };

    public static void Show(IWin32Window owner, Exception exception)
    {
        var message = exception is DomainException domain && Messages.TryGetValue(domain.MessageKey, out var translated)
            ? translated
            : exception is DomainException ? "İşlem iş kuralları nedeniyle tamamlanamadı." : "İşlem tamamlanamadı. Bağlantıyı kontrol edip tekrar deneyin.";

        XtraMessageBox.Show(owner, message, "GymCore AI", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }
}
