# Flutter entegrasyonu — Faz 2.1.5

Tarih: 8 Aralık 2026. İncelemeye bırakıldı; bu faz commit/push edilmedi.

## Önceki aşamanın güvenceye alınması

Faz 2.1.4, `5a8ddd4 feat: support multiple exam preparations and persistent selection`
commit'iyle main → origin/main gönderildi. Önceden kalan ios-native-a1.md,
ui-ux-audit.md ve exam-catalog-expansion.md değişiklikleri korunarak dışarıda bırakıldı.

## Flutter akışları

- Katalog DTO'su kategori, seçilebilirlik, sürüm, kaynak ve profil gereksinimini okur.
- Profil DTO'su alan/dil adını, kapasiteyi, zorunlu üyeleri ve alternatif grupları backend'den alır.
- ALES, DGS ve üç KPSS alt türü doğrudan; TYT/AYT/YDT/MSÜ/YDS profil seçimiyle oluşturulur.
- Dil ve alan seçimi açık kullanıcı eylemidir. Tek seçenekli profil de açıkça seçilir.
- Her alternatif grupta tam bir seçim gerekir. Formda yalnız hazırlığın selectedSectionIds üyeleri görünür.
- Hedef üst sınırı profil questionCapacity veya hazırlık DTO'sundaki maximumTargetNet'tir.
  Eski yüksek hedefler otomatik değiştirilmez; kullanıcı uygun değeri girerek kaydeder.
- Hazırlıklarım: liste, yeni hazırlık, seçme, hedef düzenleme, arşivleme, geri yükleme,
  hazırlığa özel sayfalı geçmiş. Arşivlemeden önce verilerin silinmediğini anlatan onay vardır.
- Ana sayfada Hazırlıklarım geçiş düğmesi ve profilli hazırlığın alan/dil etiketi bulunur.
- Onboarding/goal akışında mevcut beş adım ve tasarım bileşenleri korunmuştur.
  Yeni premium tasarım yapılmamıştır.
- Arşivli denemelerin detayları okunabilir; yazma düğmeleri hazırlık durumu doğrulanmadan
  açılmaz. Arşivli form açılması da engellenir; backend ayrıca kesin yetki kontrolünü yapar.
- Eski genel KPSS/YKS için yeni tür seçme ve eski geçmişe erişim sunulur. Otomatik eşleme,
  tarih/hedef değiştirme veya eski hazırlığı silme yapılmaz.

## API ve hesaplama sözleşmesi

Kullanılan mevcut endpoint'ler: GET /api/exams, /api/exams/{id}/profiles,
/api/exams/{id}/sections; GET/POST /api/user-exams; GET/PUT /api/user-exams/{id};
GET /api/user-exams/active; POST /api/user-exams/{id}/{select|archive|restore}.
Geçmiş: GET /api/mock-exams?preparationId=...&page=... .

Yeni deneme POST gövdesinde preparationId vardır. Düzenleme, detayın preparationId'sini ve
sonuç snapshot'larını korur. Silme deneme ID'siyle yapılır; sunucu sahiplik/arşiv kontrolünü sürdürür.
Yeni bir backend endpoint'i veya auth sözleşmesi eklenmedi.

Net hesaplaması Flutter'da yapılmaz. Flutter yalnız soru sayısı/doğru/yanlış/boş doğrulaması
ve gösterim yapar. Penalized/CorrectOnly metadata'sı okunur; YDS sonucu backend netidir,
100 üzerinden resmî puan olarak etiketlenmez. Negatif net ve decimal-string sonuç/analitik
sözleşmesi korunur. Eski hedef DTO'sundaki JSON sayı sözleşmesi değiştirilmez; hedef okuyucu
sayı ve decimal string kabul eder, hedef yazımı mevcut sayı sözleşmesini kullanır.

## Bağlam ve cache izolasyonu

Sunucudaki seçili hazırlık uygulama başlangıcında yeniden yüklenir. Seçme/arşivleme/geri yükleme
sonrasında seçili bağlam tekrar okunur; geri yükleme otomatik seçme değildir.
Dashboard, statistics ve varsayılan geçmiş seçili hazırlığa ve kullanıcıya bağlı kalır.
Riverpod yeniden hesaplanan provider'ın eski Future sonucunu yeni duruma yayınlamaz.
Hazırlık controller epoch kontrolü eski kullanıcı/istek yanıtlarını reddeder.

Yeni form açılışında hazırlık kimliği sabitlenir. Profil/bölümler bu hazırlığın detayından gelir.
Formun POST hedefi daha sonraki seçimden etkilenmez. Düzenleme yeni katalog yerine kayıtlı
snapshot üyelerini kullanır. Kullanıcı değişimi/logout, sahipli provider'ları yeniden kurar;
auth guard eski ekranı kaldırır. Hazırlık bazlı geçmiş family anahtarı (preparationId,page),
form anahtarı (mockId,preparationId) olur. Kalıcı yeni cache eklenmedi.
Deneme mutation controller'ı dashboard, istatistik, varsayılan ve hazırlık bazlı geçmişi
merkezi olarak invalidate eder. Mevcut auth/JWT/Google davranışı değiştirilmedi.

## Kullanıma hazır katalog ve migration

Test edilmiş katalog: ALES, KPSS Lisans, KPSS Ön Lisans, KPSS Ortaöğretim, DGS,
MSÜ, YDS, TYT, AYT, YDT. AYT SAY/EA/SÖZ, YDT beş ve YDS on dil profili mevcut
backend kaynaklarından gelir. Alternatif sorular profil setiyle tek sayılır.

`20261207165503_EnableProfiledExamCatalogs` yalnız Exam ID sonları 5,6,10,11,12 için
IsSelectable=true ve UnavailableReason=null günceller. Up SQL'i incelendi: beş UPDATE,
migration geçmişi INSERT ve transaction/tekrar-uygulama koruması. Şema, kullanıcı, hazırlık,
deneme, snapshot veya net değişikliği yok. Down yalnız bu beş katalog bayrağını tekrar
kapatır; kullanıcı verisi silmez. EF scaffold genel veri kaybı uyarısı verdi; üretilen SQL'de
DROP/DELETE/yeniden hesaplama bulunmadığı doğrulandı.

Gerçek Development/Production veritabanına hiçbir migration uygulanmadı. Dolayısıyla mevcut
çalışan gerçek backend/telefon henüz bu kataloğa geçirilmiş sayılmaz. Önceki 2.1.1–2.1.4
migration'ları da ortamda bekliyor olabilir; cihaz aşamasında salt okunur geçmiş kontrolü gerekir.

## Auth başlangıç testi incelemesi

Aralıklı test tek başına yeniden çalıştırıldı ve geçti; bu çalışmada ObjectDisposedException
tekrar üretilmedi. Önceki hata ve mevcut WebApplicationFactory/minimal API yaşam döngüsü,
başlangıç doğrulaması başarısızken entry point'in host'u dispose etmesiyle deferred host'un
asıl OptionsValidationException yerine disposed provider gözlemleyebilmesine işaret ediyor.
Bu nedenle test, ReleaseHardeningTests'teki gibi host'un başlangıç ve disposal'ını kendisi
sahiplenir. Gerçek AddNetPusulaAuthentication + ValidateOnStart kaydı kullanılır, geçerli
issuer/audience ile yalnız imza anahtarı boş bırakılır; exception türü ve JwtOptions tipi
doğrulanır. Üretim doğrulaması gevşetilmedi, test atlanmadı. Düzeltme sonrası tekil test ve
tam backend paketi geçti. Aralıklı hata tekrar üretilemediği için yarış teşhisi bu sınıra tabidir.

## Doğrulama

- Backend: `dotnet test backend -c Release`: **296/296**, atlanan 0 (önceki 285 + 11 yeni vaka).
  Debug API dosyaları kullanımda olduğundan Release çıktıları kullanıldı.
- On sınav için test amaçlı katalog açma olmadan seçim → hazırlık → deneme → dashboard/statistics
  API zinciri; TYT → AYT → TYT ve yeniden istemci açılışında seçim/geçmiş koruması doğrulandı.
- Mevcut kapalı-katalog güvenlik testleri kaldırılmadı; açık seed yerine test fixture'ı katalog
  kapatıp gate davranışını denetler. Eski beş kayıt beklentisi yeni on kayıtla güncellendi.
- Flutter 3.38.0: **266/266** (önceki 251 + 15 yeni entegrasyon testi).
- Flutter analyze: **temiz**.
- EF has-pending-model-changes: **model değişikliği yok**.
- İzole PostgreSQL 16: **1/1 migration/veri koruma testi**. 127.0.0.1:55449 üzerindeki
  disposable multi_test_phase215 veritabanı kullanıldı; uygulama .env'si okunmadı.
  Zincir, iki tekrar migrate ve iki idempotent SQL uygulaması, legacy kimlikler/hedefler,
  sonuç snapshot/netleri, çoklu hazırlık eşzamanlılık kontrolleri ve on seçilebilir kayıt doğrulandı.
  Container --rm ile durdurulup kaldırıldı. Mevcut iki PostgreSQL container'ına dokunulmadı.
- git diff --check: geçti; önceden değişmiş ios-native-a1.md için LF/CRLF bildirimi var.
- gen-l10n mevcut synthetic-package ayarının etkisiz olduğunu bildiriyor; bu fazda ayar değiştirilmedi.
- İlk ara çalışmalardaki eski DTO fixture/katalog sayısı beklentileri ve yeni test import sorunu
  giderildi; başarısızlıklar saklanmadı. Aşağıdaki son sonuçlar bunlardan sonraki çalışmalardır.

## Sınırlar ve Faz 2.1.6 gerçek cihaz planı

Bu fazda APK/gerçek cihaz uçtan uca testi yapılmadı; Codemagic/GitHub Actions başlatılmadı.
Windows testleri gerçek cihaz ekranı veya Google girişinin yeniden doğrulandığı anlamına gelmez.
Yeni metinler mevcut Türkçe arayüz diliyle eklendi; yeni dil desteği eklenmedi.

1. Kullanıcı onayından sonra Development migration geçmişini ve yedeğini kontrol et; bekleyen
   migration zincirini ayrıca onayla. Production'a bağlanma.
2. FVM 3.38.0 ile Development APK hazırla; API health ve ADB reverse bağlantısını kontrol et.
3. Gerçek kullanıcı verilerini değiştirmeden ayrı onaylı test hesabında on sınav seçimi,
   AYT alanları, YDT/YDS dilleri ve Din/alternatif Felsefe seçeneklerini dene.
4. TYT/AYT/YDS hazırlıkları arasında geçiş, kapat/aç, hedef düzenleme, arşiv/geri yükleme,
   geçmiş detay/düzenleme ve deneme silme akışlarını doğrula.
5. 10 doğru/4 yanlış YDS=10 net ve Penalized=9 net; negatif ve boş sonuçları kontrol et.
6. Geç yanıt, çevrimdışı hata, tekrar dene, logout/başka kullanıcı ve eski KPSS/YKS geçişini kontrol et.
7. Küçük ekran/büyük yazı/klavye ve Türkçe profil etiketlerini görsel olarak kullanıcıyla değerlendir.

## Değişen dosyalar

- `backend/src/NetPusula.Infrastructure/ExamProfileSeed.cs`
- `backend/src/NetPusula.Infrastructure/ExamSeed.cs`
- `backend/src/NetPusula.Infrastructure/Migrations/20261207165503_EnableProfiledExamCatalogs.Designer.cs`
- `backend/src/NetPusula.Infrastructure/Migrations/20261207165503_EnableProfiledExamCatalogs.cs`
- `backend/src/NetPusula.Infrastructure/Migrations/NetPusulaDbContextModelSnapshot.cs`
- `backend/tests/NetPusula.Tests/AuthSecurityTests.cs`
- `backend/tests/NetPusula.Tests/ExamApiTests.cs`
- `backend/tests/NetPusula.Tests/ExamCatalogTests.cs`
- `backend/tests/NetPusula.Tests/ExamProfileTests.cs`
- `backend/tests/NetPusula.Tests/FlutterCatalogFlowTests.cs`
- `backend/tests/NetPusula.Tests/MultiPreparationMigrationTests.cs`
- `mobile/lib/core/routing/app_router.dart`
- `mobile/lib/features/auth/presentation/home_screen.dart`
- `mobile/lib/features/mock_exams/application/mock_exam_controller.dart`
- `mobile/lib/features/mock_exams/data/mock_exam_repository.dart`
- `mobile/lib/features/mock_exams/domain/mock_exam.dart`
- `mobile/lib/features/mock_exams/presentation/mock_exam_screens.dart`
- `mobile/lib/features/preparation/application/preparation_controller.dart`
- `mobile/lib/features/preparation/data/preparation_repository.dart`
- `mobile/lib/features/preparation/domain/preparation.dart`
- `mobile/lib/features/preparation/presentation/goal_screen.dart`
- `mobile/lib/features/preparation/presentation/preparations_screen.dart`
- `mobile/test/mock_exam_test.dart`
- `mobile/test/preparation_integration_test.dart`
- `docs/flutter-integration-phase-2-1-5.md` (bu rapor)
