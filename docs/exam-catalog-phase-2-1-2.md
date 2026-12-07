# Sınav katalogları — Faz 2.1.2

Tarih: 7 Aralık 2026. Kapsam: katalog ve sunucu seçilebilirlik koruması.

## Önceki aşamanın güvenceye alınması

Onaylanan Faz 2.1.1'in 17 dosyası `ac4d8be` ile main dalında commit edildi ve
origin/main'e gönderildi. Mesaj: `feat: support exam-specific scoring rules and historical snapshots`.
Önceden kalan `docs/ios-native-a1.md`, `docs/ui-ux-audit.md` ve
`docs/exam-catalog-expansion.md` değişiklikleri korunup commit dışında bırakıldı.
Faz 2.1.2 commit/push edilmedi.

## Katalog

GUID ön eki `00000000-0000-0000-0000-`; aşağıda son 12 hanenin sayısal değeri verilmiştir.
Mevcut 1–6 sınav kimlikleri ve ALES 301/302 bölüm kimlikleri değişmedi.
Yeni üç sınav + 18 bölüm: toplam 9 sınav, 20 bölüm.

| Sınav / Exam ID | Bölümler (bölüm ID: soru) | Toplam | Kural | Seçilebilir |
|---|---|---:|---|---|
| ALES / 3 | Sayısal 301:50, Sözel 302:50 | 100 | Penalized / 4 | Evet, mevcut |
| DGS / 4 | Sayısal 401:50, Sözel 402:50 | 100 | Penalized / 4 | Evet |
| KPSS Lisans / 7 | GY 701:60, GK 702:60 | 120 | Penalized / 4 | Evet |
| KPSS Ön Lisans / 8 | GY 801:60, GK 802:60 | 120 | Penalized / 4 | Evet |
| KPSS Ortaöğretim / 9 | GY 901:60, GK 902:60 | 120 | Penalized / 4 | Evet |
| MSÜ / 5 | Türkçe 501:40, Tarih 502:5, Coğrafya 503:5, Felsefe 504:5, Din/alternatif Felsefe 505:5, Matematik 506:40, Fizik 507:7, Kimya 508:7, Biyoloji 509:6 | 120 | Penalized / 4 | Hayır |
| YDS / 6 | Yabancı Dil Testi 601:80 | 80 | CorrectOnly / null | Hayır |
| Genel YKS / 1 | Oturum/profil bekleniyor | — | — | Hayır |
| Genel KPSS / 2 | Kullanıcı eğitim düzeyini seçmeli | — | — | Hayır |

Penalized: doğru − yanlış / 4. CorrectOnly: doğru. YDS'de yapay bölen yok;
yanlış cevaba ceza uygulanmıyor. Decimal hesap ve decimal-string sözleşmesi korunuyor.
MSÜ 505 tek bir alternatif slotudur; Din ve alternatif Felsefe ayrı ayrı toplanmaz.
Bu slot henüz kullanıcı tercihi saklamaz; bu nedenle MSÜ kullanılabilir ilan edilmez.
YDS yalnız çoktan seçmeli test kataloğudur; yazılı/çeviri sınavları kapsam dışıdır.
Dil tercihi hazırlığa bağlanmadığı için YDS'de yeni hazırlık/deneme engellenir.

## Model ve kaynaklar

Düz somut Exam kayıtları kullanıldı; ExamProfile veya çoklu hazırlık geliştirilmedi.
`CategoryCode`: üç yeni KPSS ve eski KPSS için KPSS; diğerleri kendi sınav kodu.
`CatalogVersion=1`: bu metadata sisteminin ilk sürümü; GUID'den bağımsızdır.
`SourceReference`: rapordaki 2026 ÖSYM kılavuzu URL'si, ilgili Exam üzerinde tutulur.
`IsSelectable`: yeni hazırlık oluşturulabilirliği; `HasCompleteSectionConfiguration`
ile birlikte kontrol edilir. `UnavailableReason` makine kodları:
`SubtypeSelectionRequired`, `AlternativeSelectionRequired`, `LanguageSelectionRequired`.
Kaynak listesi ve araştırma ayrıntısı: [katalog genişleme raporu](exam-catalog-expansion.md).
Eski genel KPSS'nin Lisans kaynak bağlantısı alt türe eşleme anlamına gelmez; kayıt kapalıdır.

## API ve eski kullanıcıların korunması

- `GET /api/exams` yalnız aktif, seçilebilir ve tam yapılandırılmış sınavları döndürür.
  Mevcut Flutter bu listeyi kullandığı için yeni UI veya parser değişikliği gerekmez.
- `GET /api/exams/{id}` eski aktif katalog kimliklerini okumaya devam eder; yeni
  metadata DTO'ya ek alan olarak dahil edilir. Entity serileştirilmez.
- Bölüm endpoint'i katalog verisini okumaya devam eder; bölüm bulunması hazır olma
  anlamına gelmez. Sunucu doğrudan POST ile korumanın aşılmasına izin vermez.
- Hazır olmayan sınav için yeni hazırlık isteği 409; mevcut hazırlığı deaktive etmez.
- Hazır olmayan aktif hazırlığa yeni deneme eklemek 409; geçmiş sonuçların okunması
  ve snapshot ile düzenlenmesi korunur. Eski KPSS/YKS otomatik eşlenmez.
- ALES/DGS hedef üst sınırı 100, KPSS türlerinde 120; mevcut backend doğrulamasından
  türetilir. Kapalı katalogların tam hedef limiti ilan edilmez; eski hedefler değişmez.
- İstatistikler mevcut UserExam kapsamını kullanır; yeni KPSS türlerinin Exam ID'leri
  ve bölüm setleri ayrıdır. Farklı türlerin bölümleri bir denemeye karıştırılamaz.
- Liste endpoint'inin mevcut sınav başına limit sorgulama yaklaşımı korundu:
  bu katalogda 1 liste + 5 küçük bölüm sorgusu. Yeni raporlama/analitik sorgusu yok.

## Migration ve SQL güvenliği

Migration: `20261207155004_ExpandExamCatalog`.

- Exams'e 5 metadata sütunu ekler; altı mevcut katalog satırının metadata'sını
  günceller. DGS tam yapılandırma bayrağı açılır.
- Üç KPSS Exam ve 18 ExamSection sabit GUID ile eklenir.
- Users, UserExams, MockExams, MockExamResults üzerinde veri değişikliği yok.
- ALES bölüm adları/soru sayıları/bölenleri ve mevcut tarihsel snapshot'lar değişmez.
- Up SQL: 5 ALTER ADD, 3 Exam INSERT, 18 bölüm INSERT, 6 Exam UPDATE;
  DELETE, DROP, TRUNCATE, tablo yeniden oluşturma veya net yeniden hesaplama yok.
- Otomatik üretilen Down katalog satırlarını silebildiği için kaldırıldı; Down açıkça
  NotSupportedException verir. Geri dönüş veri koruyan ayrı forward migration gerektirir.
- İncelenen idempotent SQL `backend/obj/catalog-212.sql` yerel/ignored çıktıdır.
- Development/Production migration uygulanmadı, çalışan API yeniden başlatılmadı.
  Yeni kataloglar gerçek ortamda henüz görünmez; dağıtım/migration ayrı onay gerektirir.

## Doğrulama

| Kontrol | Sonuç |
|---|---|
| `dotnet test backend -c Release` | 244/244 geçti; 17 yeni vaka; son çalışmada uyarı yok |
| FVM Flutter 3.38.0 `flutter analyze` | Temiz |
| FVM Flutter 3.38.0 `flutter test` | 251/251 geçti |
| EF has-pending-model-changes (Release) | Bekleyen model farkı yok |
| `git diff --check` | Geçti; önceki iOS dokümanında yalnız LF/CRLF bildirimi |
| İzole PostgreSQL 16 | CatalogMigrationTests 1/1 geçti |

PostgreSQL testi yalnız `127.0.0.1:55449` üzerinde geçici
`netpusula-catalog-test-212` container'ında, `catalog_test_212` veritabanında
çalıştı. Mevcut container/volume kullanılmadı. Container `--rm` ile çalıştırılıp
sonrasında durdurularak kaldırıldı. Gerçek kullanıcı bilgileri kullanılmadı.
Boş veritabanında önce scoring migration'ına kadarki zincir uygulandı; sentetik
iki kullanıcı, ALES ve eski genel KPSS hazırlıkları ve tarihsel ALES sonucu eklendi.
Yeni migration iki kez çağrıldı; idempotent PostgreSQL SQL script'i ayrıca iki kez
çalıştırıldı. Kimlikler, hedefler, kullanıcı/preparation/result sayıları, snapshot
soru sayısı 40 ve bölen 3 ile kesirli tarihsel net aynen korundu. Son katalog
9 sınav/20 bölüm, yeni KPSS türleri ayrı; YDS CorrectOnly/null doğrulandı.
Yerelde çalışan backend DLL'lerini kilitlememek için testler Release yapılandırmasında
çalıştırıldı; mevcut Development servisinin davranışı değiştirilmedi.

Yeni test kapsamı: 7 katalog satırı/toplam/kural testi, sabit ID benzersizliği,
4 hazır olmayan sınavda API koruması ve geçmiş düzenleme testi, 4 hazır sınavda
hedef limiti/deneme/decimal-string testi, migration/data koruma testi (17 yeni vaka).
Mevcut testlerin sabit katalog sayısı beklentileri yeni 9/20 toplamına uyarlandı;
ALES testlerinde rastgele ilk bölüm yerine ALES kapsamı açıkça belirtildi.
Eski YKS'ye yeni hazırlık oluşturmayı bekleyen testler yeni güvenlik politikasına uyarlandı.

İlk geliştirme doğrulaması eksik KPSS üst kayıtları nedeniyle FK hatası verdi;
seed ve migration düzeltildi. Sonraki çalışmada yeni migration test fixture'ının
ScoringModeSnapshot alanı eksikti; fixture'a açık Penalized=0 eklendi.
Bu hatalar kullanıcı veritabanında oluşmadı. Scaffold'un veri kaybı uyarısı üzerine
Up SQL ve Down incelendi; güvenli olmayan geri alma engellendi.

## Sonraki faza bağlı özellikler / sınırlar

MSÜ alternatif tercih ve YDS dil bağlamı; YKS oturumları, AYT profilleri; eski genel
KPSS/YKS için kullanıcı seçimli geçiş UX'i; birden fazla saklanan hazırlığa dönüş
bu fazda yoktur. Eski uygulama kapalı katalog için mevcut genel conflict mesajını
kullanır; özel açıklamalı geçiş ekranı ayrıca ele alınmalıdır.
Auth/Google, Flutter tasarımı, kullanıcı verileri ve CI yapılandırması değiştirilmedi.
Codemagic/GitHub Actions build başlatılmadı.

## Değişen dosyalar

- `backend/src/NetPusula.Api/ExamEndpoints.cs`
- `backend/src/NetPusula.Application/Exams/ExamDtos.cs`
- `backend/src/NetPusula.Domain/Exam.cs`
- `backend/src/NetPusula.Infrastructure/DomainModelConfiguration.cs`
- `backend/src/NetPusula.Infrastructure/ExamSeed.cs`
- `backend/src/NetPusula.Infrastructure/Migrations/NetPusulaDbContextModelSnapshot.cs`
- `backend/src/NetPusula.Infrastructure/MockExams/MockExamService.cs`
- `backend/src/NetPusula.Infrastructure/Preparations/PreparationService.cs`
- `backend/tests/NetPusula.Tests/DashboardTests.cs`
- `backend/tests/NetPusula.Tests/DatabaseTests.cs`
- `backend/tests/NetPusula.Tests/ExamApiTests.cs`
- `backend/tests/NetPusula.Tests/PreparationTests.cs`
- `backend/tests/NetPusula.Tests/ScoringMigrationTests.cs`
- `backend/tests/NetPusula.Tests/StatisticsTests.cs`
- `backend/src/NetPusula.Infrastructure/Migrations/20261207155004_ExpandExamCatalog.Designer.cs`
- `backend/src/NetPusula.Infrastructure/Migrations/20261207155004_ExpandExamCatalog.cs`
- `backend/tests/NetPusula.Tests/CatalogMigrationTests.cs`
- `backend/tests/NetPusula.Tests/ExamCatalogTests.cs`
- `docs/exam-catalog-phase-2-1-2.md`
