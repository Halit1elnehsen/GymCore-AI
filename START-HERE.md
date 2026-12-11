# GymCore AI — Codex aktarım notu

Bu paket onaylı proje belgelerini içerir; uygulama kaynak kodu ilk aşamada henüz yoktur. Kullanıcı tasarım v1.0'ı ve dört günlük Master Planı 11 Aralık 2026'da onayladı. Her seferinde yalnızca onaylı bir günlük görevi yürüt ve gün sonunda sonraki gün için dur.

## İlk oturum

1. `AGENTS.md`, onaylı tasarım, `docs/design/APPROVAL-AND-REFERENCES.md`, ER kaynakları ve dört günlük Master Planı oku.
2. Windows ortamını ve GitHub/lokal repo durumunu gizli bilgileri göstermeden doğrula.
3. `T01 — Day 1: Foundation` göreviyle başla. Alt görevleri sırasıyla yürüt; bağımlılık engeli varsa bağımsız işleri sürdür.
4. Yazılım kurmadan veya sistem ayarlarını değiştirmeden önce kullanıcıdan izin al. Gerçek sürümleri, komutları, sonuçları, engelleri ve doğrulanmış commit'leri `docs/verification/PROGRESS.md` dosyasına yaz.
5. Her başarılı ve test edilmiş alt görevi Conventional Commits ile commit edip push et. Test edilmemiş/bitmemiş işi tamamlandı gösterme.
6. Gün 1 kabul kapısında rapor verip dur. Gün 2 için kullanıcı onayı bekle.

## GitHub ayarları

- Depo: `GymCore-AI`
- Görünürlük: public
- Varsayılan dal: `main`
- Commit biçimi: Conventional Commits
- Hedef sürüm: `v1.0.0`

API anahtarı, parola, bağlantı dizesi, özel NuGet feed kimlik bilgisi, gerçek kişisel veri, log veya veritabanı dökümü commit etme.

## Belgeler

- `docs/superpowers/specs/2026-12-11-gymcore-ai-design.md` — onaylı tasarım v1.0.
- `docs/superpowers/plans/2026-12-11-gymcore-ai-master-plan.md` — 4 günlük görev ve 16 sıralı alt görev.
- `docs/design/APPROVAL-AND-REFERENCES.md` — onay kaydı; Sporsis yalnızca işlevsel esin kaynağıdır.
- `docs/design/ER-DIAGRAM.md`, `.dot`, `.png` — beş tablonun ER modeli.
- `AGENTS.md` — görev ve güvenlik kuralları.
