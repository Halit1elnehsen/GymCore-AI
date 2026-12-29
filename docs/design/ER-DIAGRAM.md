# GymCore AI — ER diagramı ve veri modeli

Bu özgün şema tasarım belgesinin §6 bölümünü uygular. Sporsis'in halka açık ürün özellikleri yalnız işlevsel referanstır; gerçek iç şeması bilinmiyor. Uygulamada doğrulanan ortam PostgreSQL 18.7, UTF-8, ICU tr-TR, EF Core 10.0.16 ve Npgsql provider 10.0.4'tür. Tarihler ve para: tasarım belgesi §6–7.

```mermaid
erDiagram
    MEMBERS ||--o{ MEMBERSHIPS : owns
    MEMBERSHIP_PLANS ||--o{ MEMBERSHIPS : defines
    MEMBERSHIPS ||--o{ PAYMENTS : receives
    MEMBERSHIPS ||--o{ CHECK_INS : authorizes
    MEMBERSHIPS ||--o{ MEMBERSHIP_FREEZES : suspends
    MEMBERS {
        bigint id PK
        varchar(120) full_name
        varchar(30) phone "nullable"
        varchar(254) email "nullable"
        boolean is_active
        timestamptz created_at
    }
    MEMBERSHIP_PLANS {
        bigint id PK
        varchar(80) name UK
        int duration_days
        numeric price "12,2"
        boolean is_active
        timestamptz created_at
    }
    MEMBERSHIPS {
        bigint id PK
        bigint member_id FK
        bigint plan_id FK
        varchar(80) plan_name_snapshot
        date start_date
        date end_date_exclusive
        numeric agreed_price "12,2"
        timestamptz cancelled_at "nullable"
        timestamptz created_at
    }
    MEMBERSHIP_FREEZES {
        bigint id PK
        bigint membership_id FK
        date start_date
        date end_date_exclusive
        varchar(300) reason
        timestamptz created_at
        date released_on "nullable"
    }
    PAYMENTS {
        bigint id PK
        bigint membership_id FK
        numeric amount "12,2"
        varchar(20) method
        timestamptz paid_at
    }
    CHECK_INS {
        bigint id PK
        bigint membership_id FK
        timestamptz check_in_at
        timestamptz check_out_at "nullable"
    }
```

- PK: bigint identity. FK: RESTRICT/NO ACTION. Tüm FK alanları indeksli. Boş olmayan alanlar NOT NULL; nullable olanlar yukarıda işaretli.
- Plan adının `lower(name)` değeri benzersiz; fiyat >= 0, süre 1–3650 gün; üyelik bitişi başlangıçtan sonra; tutar > 0; ödeme yöntemi Cash/Card/BankTransfer; çıkış zamanı >= giriş.
- Üyelik fiyatı, adı ve süre bilgisi satış anında korunur. Üyelik durumu ve borç hesaplanır, ayrı kolon değildir.
- Açık ziyaretler için membership_id partial unique index (`check_out_at IS NULL`); farklı üyelikler üzerinden aynı üyenin ikinci açık ziyareti, üye satır kilidi ve transaction ile engellenir.
- Çakışan üyelikleri ve fazla tahsilatı engellemek için ilgili üye satırı `FOR UPDATE` ile kilitlenir; paket de gerekiyorsa sonra kilitlenir. Uygulama dışından iş verisi yazımı desteklenmez.
- Üyelik takvimi Europe/Istanbul, bitiş günü hariç (`start <= today < end`). Para PostgreSQL numeric(12,2) ve C# decimal. UTC olay zamanları timestamptz.
- Silme: ilişkisiz üyeler/paketler silinebilir; geçmiş varsa pasifleştirme. Ödeme ve ziyaret geçmişi korunur.

Kaynak: tasarım belgesi §6–7; https://sporsis.com/ (işlevsel referans, şema kaynağı değil).

## Gün 4 şema kontrolü — 13.12.2026

Mermaid diyagramı ve üretilmiş PNG, EF Core entity configuration dosyaları, migration'lar ve PostgreSQL testleriyle karşılaştırıldı. Beş tablo, kolon adları/türleri, FK bağlantıları ve indeksler aynı kaldı; T04'te yeni migration gerekmediği için ER yapısı değişmedi. Kaynak DOT dosyası ve PNG aynı şema görünümünü korur. Güncel PostgreSQL/EF Core sürüm bilgisi yukarıda düzeltildi.


## 29 Aralık · Üyelik dondurma

Yeni membership_freezes tablosu üyelik başına geçmişi korur. Başlangıç dahil, bitiş hariçtir. released_on erken kaldırma günüdür. Uzatma başlangıçta ayrılır, erken kaldırmada yalnız geçen günler bırakılır. Aynı gün kaldırmada uzatma sıfırdır. Geleceğe planlanan dondurma kaldırılabilir. Üye kilidi altında süre uzatımı başka üyelikle çakışıyorsa tüm işlem reddedilir.

Yeni migrasyon yalnız bu tabloyu, kısıtları ve indeksini ekler. Mevcut beş tablodaki satırlar değişmez. Güncel PNG ve UML PDF, render_diagrams.py ile üretilir.
