# Faz 2.1.1 — Net hesaplama altyapısı

7 Aralık 2026. Temel `main / 758b6bc`. Değişiklikler inceleme için uncommitted.
Katalog genişletme, ExamProfile, çoklu hazırlık ve UI değişiklikleri kapsam dışıdır.

## Uygulanan kararlar

- Domain `ScoringMode`: `Penalized=0`, `CorrectOnly=1`.
- Penalized: decimal `doğru - yanlış / bölen`; bölen null, sıfır veya negatif olamaz.
- CorrectOnly: doğru sayısı; bölen mutlaka null. Sıfır veya büyük yapay bölen yok.
- Bilinmeyen modlar reddedilir. Pozitif soru sayısı, negatif olmayan sayaçlar,
  toplamın soru sayısını aşmaması ve taşmaya karşı long toplam korunur.
  Kaydetme servisinde boş sayısı Q−D−Y olarak doğrulanmaya devam eder.
- Negatif net ve kesirli decimal hassasiyeti korunur. Varsayılan mod Penalized;
  mevcut çağrılar davranış değiştirmeden çalışır.
- ExamSection modu ve nullable böleni tutar. MockExamResult modu, böleni, soru
  sayısını ve bölüm görüntüleme bilgilerini oluşturulurken snapshot olarak alır.
  Katalog değişikliği eski sonuçları değiştirmez. Düzenleme aynı snapshot'ı kullanır.
- MockExamService, sonuç nesnesinin Net hesabını kullanmaya devam eder. Dashboard
  ve Statistics projeksiyonları snapshot modunu da taşıyarak aynı hesaplayıcıyı çağırır.
  Sıralama, range, sahiplik ve aktif hazırlık davranışları değişmez.

## API ve ALES uyumluluğu

Mevcut ALES ID'leri, iki bölüm, 50+50 soru ve bölen 4 korunmuştur. Seed'e yalnız
bu iki satır için açık Penalized modu eklendi; yeni sınav/bölüm yok.

Katalog bölüm DTO'suna ek `scoringMode` string alanı geldi; `penaltyDivisor`
nullable oldu. Mevcut ALES için sayı 4 kalır. Deneme save request'i değişmedi;
mod veya bölen istemciden kabul edilmez. Net/aggregate alanlarının decimal-string
sözleşmesi değişmedi. Flutter mevcut MockSection parser'ı mod/bölen üzerinden hesap
yapmadığından değişiklik gerektirmiyor; auth/Google/JWT akışlarına dokunulmadı.

Haricî istemci sınırı: ileride CorrectOnly bölümü katalogda sunulduğunda nullable
böleni kabul etmeyen istemciler uyarlanmalı. Bilinmeyen JSON alanlarını reddeden
haricî istemciler ek scoringMode alanını da değerlendirmeli. Bu aşamada böyle bir
katalog yayınlanmadı. Yeni backend, yeni schema gerektirir; gerçek DB migration'ı
onaylanmadan mevcut yerel API yeni binary ile yeniden başlatılmadı.

## Migration ve SQL güvenlik incelemesi

Hazırlanan migration: `20261207112415_AddScoringMode`.

Up işlemi transaction içinde eski iki ceza check constraint'ini kaldırır, bölen
sütunlarının NOT NULL şartını gevşetir, mod sütunlarını NOT NULL DEFAULT 0 ile
ekler ve mod/bölen çiftini doğrulayan constraint'leri kurar:

- Mod 0: bölen IS NOT NULL ve >0.
- Mod 1: bölen IS NULL.
- Diğer modlar: reddedilir.

Mevcut sonuçlara sadece varsayılan Penalized modu gelir. Ceza bölenleri, cevaplar,
kimlikler, hedefler, tarihsel soru sayısı ve isim snapshot'ları güncellenmez.
İki ALES seed satırının modunu 0 yapan UPDATE vardır. PostgreSQL Up SQL'inde
DELETE, tablo yeniden oluşturma, kullanıcı verisi dönüşümü veya net yeniden
hesaplama yoktur. Net zaten saklanan bir aggregate sütunu değil, snapshot'lardan
türetilir; aynı eski girdiler aynı decimal sonucu verir.

EF scaffolding veri kaybı olasılığı uyarısı verdi. Üretilen Down, null bölenleri 0'a
dönüştürmeye çalıştığı için güvenli değildi. Down şimdi bilinçli olarak
NotSupportedException ile durur. Veri içeren ortamda downgrade yerine ayrıca
incelenmiş forward migration gerekir; otomatik veri kayıplı geri alma sunulmuyor.

SQL `backend/obj/scoring-211.sql` altında üretildi ve incelendi; ignored doğrulama
çıktısıdır. Gerçek Development/Production veritabanına uygulanmadı.

## Doğrulama sonuçları

| Kontrol | Sonuç |
|---|---|
| Backend tüm testler (`dotnet test backend -c Release --no-build`) | 227/227, 0 başarısız, 0 atlanan |
| Yeni test senaryoları | 10 ek xUnit case; önceki 217 korunuyor |
| İzole gerçek PostgreSQL migration testi | 1/1 başarılı, ayrı seçilmiş çalıştırma |
| Flutter 3.38.0 analyze --no-pub | Temiz |
| Flutter 3.38.0 test --no-pub --concurrency=1 | 251/251 başarılı |
| Model/migration tutarlılığı | Başarılı; bekleyen model değişikliği yok |
| git diff --check | Başarılı; önceden kalan iOS dokümanında LF/CRLF uyarısı |

Yeni senaryolar: 10D/4Y → 9 veya 10; tüm yanlış, tüm boş, negatif sonuç; geçersiz
mod/bölen ve soru sayısı; iki modda snapshot ve DB reload; katalog değişikliği
sonrası eski sonuç; API create/edit/list/detail/dashboard/statistics decimal-string
sonuçları. Mevcut ALES ve decimal precision testleri de tüm suite içinde geçti.
Eski MockMigrationTests, yeni sütunlar henüz yokken bölüm entity'sini tüm sütunlarıyla
okumak yerine gereken eski alanları projection ile okuyor; test amacı korunuyor.

PostgreSQL 16 için `netpusula-scoring-test-211` adlı geçici container, yalnız
127.0.0.1:55449 üzerinde ayrı `scoring_test_211` DB ile kullanıldı; uygulamanın .env
ve bağlantıları kullanılmadı. Test bağlantısı yalnız özel environment değişkeninden
alınır, localhost ve test DB adı kontrolü vardır; başlangıç migration geçmişi boş
olmalı. Yerel disposable container'da trust kullanıldı; kalıcı parola oluşturulmadı.

Önce eski AddGoogleIdentity seviyesine gelindi; sentetik kullanıcı/hazırlık/deneme
ve böleni 3 olan tarihsel sonuç eklendi. Yeni migration iki kez çalıştırıldı.
Satır sayıları, GUID'ler, cevaplar, bölüm adı, soru sayısı ve eski net aynı kaldı.
Yeni CorrectOnly sonucu null bölenle roundtrip yaptı. Geçersiz mod/bölen kombinasyonları
gerçek PostgreSQL constraint'lerinde reddedildi. Test container'ı durduruldu ve
--rm sayesinde kaldırıldı; mevcut container'lar/volume'ler değiştirilmedi.

İlk Debug test derlemesi açık Development API'nin kilitli DLL'leri nedeniyle
MSB3026 kopyalama uyarılarıyla başarısız oldu. Servis durdurulmadı; Release dizininde
derleme ve tüm testler başarıyla tekrarlandı. İlk 226 testlik çalışmadan sonra
migration testi eklenerek nihai 227 testlik tam çalışma yapıldı.

## Değişen dosyalar

- `backend/src/NetPusula.Domain/ScoringMode.cs` (yeni)
- `backend/src/NetPusula.Domain/NetCalculator.cs`
- `backend/src/NetPusula.Domain/ExamSection.cs`
- `backend/src/NetPusula.Domain/MockExamResult.cs`
- `backend/src/NetPusula.Application/Exams/ExamDtos.cs`
- `backend/src/NetPusula.Api/ExamEndpoints.cs`
- `backend/src/NetPusula.Infrastructure/DomainModelConfiguration.cs`
- `backend/src/NetPusula.Infrastructure/ExamSeed.cs`
- `backend/src/NetPusula.Infrastructure/Dashboard/DashboardService.cs`
- `backend/src/NetPusula.Infrastructure/Statistics/StatisticsService.cs`
- `backend/src/NetPusula.Infrastructure/Migrations/20261207112415_AddScoringMode.cs` (yeni)
- `backend/src/NetPusula.Infrastructure/Migrations/20261207112415_AddScoringMode.Designer.cs` (yeni)
- `backend/src/NetPusula.Infrastructure/Migrations/NetPusulaDbContextModelSnapshot.cs`
- `backend/tests/NetPusula.Tests/ScoringModeTests.cs` (yeni)
- `backend/tests/NetPusula.Tests/ScoringMigrationTests.cs` (yeni)
- `backend/tests/NetPusula.Tests/MockMigrationTests.cs`
- `docs/exam-scoring-phase-2-1-1.md` (bu rapor)

Önceki `docs/ios-native-a1.md`, `docs/ui-ux-audit.md`, `docs/exam-catalog-expansion.md`
değişiklikleri bu aşamanın kapsamı dışında korunuyor. Flutter kaynak değişikliği yok.
Test logu `mobile/build/phase211-tests.log` ignored. Commit, push veya CI build yok.
Yeni sınavları kullanılabilir yapmak sonraki onaylı aşamanın işidir; bu değişiklik
tek başına KPSS'nin boş katalog durumunu gidermeyi amaçlamaz.
