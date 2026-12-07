# Sınav profilleri — Faz 2.1.3

7 Aralık 2026. Durum: geliştirme tamamlandı, kullanıcı onayı bekleniyor.
Gerçek Development/Production veritabanlarına uygulanmadı.

## Önceki aşama

Faz 2.1.2'nin 19 dosyası `00e6e86` commit'iyle main'e kaydedilip origin/main'e
push edildi: `feat: expand exam catalog with KPSS, DGS, MSU and YDS`.
Önceden kalan ios-native-a1.md, ui-ux-audit.md, exam-catalog-expansion.md
korundu ve commit dışında bırakıldı. Faz 2.1.3 commit veya push edilmedi.

## Resmî kaynaklar

- [2026 YKS başvuru kılavuzu](https://dokuman.osym.gov.tr/pdfdokuman/2026/YKS/basvuru_kilavuz06022026.pdf):
  önceki araştırmadaki Tablo 1B ve alan ilişkileri esas alındı. Bu aşamada PDF
  resmî URL'den belleğe indirilerek dil listesi yeniden kontrol edildi: PDF
  14 ve 21, YDT Almanca/Arapça/Fransızca/İngilizce/Rusça.
  Web metin aracı bu PDF'yi açamadı; pypdf alternatif okuması kullanıldı.
  Font uyarıları oluştu; ilgili dil listesi okunabildi. Dosya repoya eklenmedi.
- [2026 YDS/2 kılavuzu](https://dokuman.osym.gov.tr/web/2026/9/basvuru-kilavuzu-8g5h1l-29160339.pdf):
  bölüm 3 ve 3.4; Almanca, Arapça, Fransızca, İngilizce, Rusça ve elektronik
  uygulanan Farsça, Yunanca, Bulgarca, İspanyolca, İtalyanca çoktan seçmeli
  kapsamdır. Diğer dillerdeki yazılı çeviri sınavları eklenmedi.
- [2026 MSÜ kılavuzu](https://dokuman.osym.gov.tr/pdfdokuman/2026/MSU/kilavuz_msd06012026.pdf):
  önceki onaylı araştırmadaki soru dağılımı ve alternatif beş soruluk kapasite korundu.
- Ayrıntılı önceki araştırma: [exam-catalog-expansion.md](exam-catalog-expansion.md).

Bunlar 2026 kurallarıdır; 2027 kılavuzu olarak sunulmaz. Ham net takibi yapılır;
ÖSYM puanı, sıralama veya tahmin üretilmez.

## Katalog ve sabit kimlikler

Aşağıdaki sayılar `00000000-0000-0000-0000-` GUID ön ekinden sonraki 12 haneyi
ifade eder. Mevcut sınav ve bölüm kimlikleri değiştirilmedi.
Yeni 3 Exam, 25 bölüm, 20 profil ve 51 profil-bölüm ilişkisi eklendi.
Toplam: 12 Exam, 45 bölüm, 20 profil. Katalogdaki alternatifleri toplamak
geçerli soru kapasitesi vermez; kapasite seçili profil setinden hesaplanır.

| Exam | ID | Zorunlu kapsam | Geçerli kapasite |
|---|---:|---|---:|
| TYT | 10 | Türkçe40, Sosyal20, Matematik40, Fen20 | 120 |
| AYT | 11 | Seçili alanın iki testi | 80 |
| YDT | 12 | Seçili dil testi | 80 |
| MSÜ | 5, korunur | Ortak bölümler + tek alternatif | 120 |
| YDS | 6, korunur | Seçili çoktan seçmeli dil testi | 80 |

TYT alt bölümleri: 1001 Türkçe40; 1002 Tarih5; 1003 Coğrafya5;
1004 Felsefe5; 1005 Din5 **veya** 1010 alternatif Felsefe5;
1006 Matematik40; 1007 Fizik7; 1008 Kimya7; 1009 Biyoloji6.
GroupCode/GroupName üst testleri belirtir; üst test ve alt bölüm aynı anda
ayrı sonuç olarak istenmez.

AYT alt bölümleri: 1101 Edebiyat24, 1102 Tarih1 10, 1103 Coğrafya1 6
(Edebiyat-Sosyal1); 1104 Tarih2 11, 1105 Coğrafya2 11, 1106 Felsefe Grubu12,
1107 Din6 **veya** 1112 alternatif Felsefe Grubu6 (Sosyal2);
1108 Matematik40; 1109 Fizik14, 1110 Kimya13, 1111 Biyoloji13 (Fen).
Dört testin benzersiz, alternatifleri tek sayan kapasitesi 160'tır.

| Profil | ID | Bölüm seti |
|---|---:|---|
| TYT GENEL | 10001 | TYT zorunluları + 1005/1010'dan biri |
| AYT SAY | 11001 | Matematik + Fen |
| AYT EA | 11002 | Edebiyat-Sosyal1 + Matematik |
| AYT SOZ | 11003 | Edebiyat-Sosyal1 + Sosyal2; 1107/1112'den biri |
| MSÜ GENEL | 5001 | 501–504, 506–509 + 510/511'den biri |
| YDS dilleri | 6001–6010 | Mevcut 601, CorrectOnly |
| YDT dilleri | 12001–12005 | Yeni 1201, Penalized/4 |

MSÜ eski birleşik 505 kaydı korunur; yeni profilde kullanılmaz. 510 Din5,
511 alternatif Felsefe5'tir. Tarihsel 505 sonuçları aynı snapshot ile kalır.
Mevcut 501–509 kimlikleri yeniden adlandırılmadı veya silinmedi.

Dil profil sırası DE, AR, FR, EN, RU, FA, EL, BG, ES, IT'dir; YDT yalnız ilk
beşini içerir. Bir dilin profili aynı sınavın başka dil profiliyle aynı hazırlığa
katılmaz. YDS yanlış cezasız, divisor null; diğer eklenen bölümler Penalized/4.
Negatif net ve decimal-string API davranışı korunur.

## Model / seçim / tarihsel kapsam

- Exam.RequiresProfile, mevcut IsSelectable yayın kapısından ayrıdır.
- ExamProfile sınav, code/name, isteğe bağlı LanguageCode, katalog sürümü ve aktif
  durum taşır. ExamProfileSection profil–bölüm üyeliği ve AlternativeGroupCode taşır.
- Null alternatif grubu zorunlu bölümdür. Her adlı grupta tam bir seçenek zorunludur;
  eksik, çift, mükerrer, yabancı bölüm veya profil reddedilir. Aynı gruptaki seçenekler
  eşit kapasitede olmalıdır. Bölüm seti yalnız sunucu kataloğundan çözülür.
- UserExam profil ID, katalog sürümü, soru kapasitesi ve sıralı seçilmiş bölüm ID
  snapshot'ını saklar. ID dizisi sınırlı bir JSON metnidir; client doğrudan yazamaz.
  Aynı hazırlıkta profil/dil değiştiren PUT sözleşmesi yoktur. Farklı seçim mevcut
  create davranışıyla yeni hazırlık oluşturur; önceki veri silinmez.
- Yeni denemeye profil ID/sürüm/seçilmiş set snapshot'ı kopyalanır. Sonuçlardaki
  soru sayısı, scoring ve display snapshot'ları mevcut biçimde korunur.
- Yeni denemede tam seçilmiş set gerekir. Profil dışı test, çift alternatif veya
  setin sonradan eksilmesi kabul edilmez. Eski deneme düzenlemesi yeni katalog
  yerine mevcut tarihsel sonuç setini kullanır.
- Hedef limitinde profilin çözülmüş kapasitesi kullanılır; AYT 160'a göre değil
  seçili 80'e göre doğrulanır. Hedef güncellemesi hazırlığın saklanan kapasitesini
  kullanır; katalog değişimi eski hedefleri sessizce değiştirmez.
- Dashboard ve statistics mevcut UserExam kapsamını korur; profil varsa yalnız
  seçilmiş katalog bölümleri başlangıç setine alınır. Tarihsel sonuçlar snapshot'tan
  okunur; seçilmeyen AYT testleri sahte sıfır sonuç olarak eklenmez.
- Birleşik alanlar ileride benzersiz bölüm üyelikli yeni profil olarak eklenebilir;
  bu fazda çoklu profil seçimi veya otomatik birleşim uygulanmadı.
- Çoklu saklanan hazırlıklar arasında seçili bağlama geçiş sistemi geliştirilmedi.

## API ve yayın kapısı

- `GET /api/exams` hâlâ yalnız beş hazır türü listeler: ALES, DGS, üç KPSS.
- TYT/AYT/YDT/MSÜ/YDS tam katalog/profil altyapısına sahip ancak
  `IsSelectable=false`, `UnavailableReason=ClientIntegrationRequired` kalır.
- `GET /api/exams/{id}` yeni `requiresProfile` alanını içerir.
- Yeni `GET /api/exams/{id}/profiles`: güvenli profil DTO'ları, dil, sürüm,
  kapasite ve zorunlu/alternatif bölüm üyelikleri. İki toplu sorgu, profil başına
  ayrı DB sorgusu yok. Bu katalog endpoint'i diğer kataloglar gibi public read-only'dir.
- Hazırlık POST'una opsiyonel `examProfileId` ve `alternativeSectionIds` eklendi.
  Eski ALES/KPSS/DGS istemcilerinin mevcut payload'ı çalışır. Profil gerektiren
  sınavda eksik/geçersiz seçim 400; doğru seçim bile yayın kapısı kapalıyken 409.
- Aktif hazırlık DTO'su profil ID/sürüm/seçili ID dizisini ek alanlar olarak döndürür.
  UserId istemciden kabul edilmez. Sahiplik/JWT kontrolleri değiştirilmedi.
- `/sections` katalog envanteridir; profil sınavlarında tüm envanteri doğrudan
  giriş formuna çevirmek doğru değildir. Gelecek Flutter entegrasyonu profile DTO
  ve hazırlığın seçilmiş setini kullanmalıdır. Kapalı sınavlara POST ile girilemez.
- Eski genel KPSS/YKS ve eski profilsiz MSÜ/YDS hazırlıkları otomatik eşlenmez.
  Okuma/geçmiş düzenleme korunur; yeni deneme için geçerli profil + açık yayın
  kapısı gerekir. Eski hazırlıklar için kullanıcı seçimli geçiş UX'i sonraki iştir.

## Migration güvenliği

`20261207160548_AddExamProfiles`:

- Exams'e RequiresProfile default false;
- UserExams'e dört nullable profil/snapshot alanı;
- MockExams'e üç nullable profil snapshot alanı;
- ExamProfiles ve ExamProfileSections tabloları, unique/primary key ve Restrict FK;
- Profil-bölüm ve hazırlık-profil composite FK'lerinde ExamId eşleşmesi zorunlu;
- 3 sınav, 25 bölüm, 20 profil, 51 ilişki eklenir. MSÜ/YDS katalog sürümü 2 olur;
  readiness kapalı kalır. Eski diğer katalog metadata'sına RequiresProfile=false gelir.

Up SQL'de DELETE/DROP/TRUNCATE, kullanıcı/hazırlık/deneme verilerini UPDATE veya
net yeniden hesaplama yoktur. PostgreSQL tablo yeniden oluşturma yoktur.
`ON DELETE RESTRICT` silme komutu değil, veri koruyan FK kuralıdır.
Eski nullable alanlar null kalır; profil tahmini/backfill yapılmaz.
Down, bağlı verileri silen otomatik geri alma yerine açık NotSupportedException
verir; geri dönüş ayrıca incelenmiş veri koruyan forward migration gerektirir.
SQL çıktısı ignored `backend/obj/profile-213.sql` dosyasındadır.

## Test ve doğrulama

| Kontrol | Sonuç |
|---|---|
| `dotnet test backend -c Release` | 273/273 geçti; 29 yeni vaka; son derlemede uyarı yok |
| Flutter 3.38.0 `flutter analyze` | Temiz |
| Flutter 3.38.0 `flutter test` | 251/251 geçti |
| EF has-pending-model-changes | Model/migration uyumlu |
| İzole PostgreSQL ProfileMigrationTests | 1/1 geçti |
| `git diff --check` | Geçti; eski iOS belgesinde LF/CRLF bildirimi |

Release kullanımı mevcut Development backend'in kilitli Debug DLL'lerine dokunmamak
içindir. Flutter kaynak/paketleri değiştirilmedi. Faz 2.1.3 kapsamında 26 dosya
(kod/test/migration/rapor) değişti; önceki üç doküman ayrıca korunuyor.

Kapsam: TYT/MSÜ iki alternatif, AYT üç alan ve grup toplamları, dil listeleri,
YDS cezasız net, duplicate/double/foreign seçenekler, profil dışı AYT testi,
hedef oluşturma/güncelleme sınırları, profil değiştirme PUT reddi, decimal-string,
profil snapshot, dil değişiminde ayrı geçmiş, dashboard/statistics bölüm kapsamı,
DB composite FK reddi, eski ALES/KPSS/DGS regresyonları.

İzole PostgreSQL 16 testi: yalnız localhost:55449 `profile_test_213`, geçici
`netpusula-profile-test-213` container'ı. Boştan önce katalog migration'ına kadar
zincir; sentetik kullanıcılar, ALES sonucu ve genel KPSS hazırlığı; yeni migration
ve ikinci uygulama; idempotent script iki tekrar. Eski ID/hedef/sonuç/snapshot
korunması, eski profil alanlarının null kalması ve yanlış profil-sınav FK reddi
başarıyla doğrulandı. Container --rm ile temizlendi. Mevcut PostgreSQL
container/volume ve Development backend kullanılmadı/değiştirilmedi.

Geliştirme sırasında yerel derlemede değişken adı hatası düzeltildi; yeni testteki
nullable uyarı giderildi. İlk SQL taraması `ON DELETE RESTRICT` ifadesini silme
olarak işaretledi; gerçek SQL statement incelemesi silme olmadığını doğruladı.
Bu kontroller gerçek kullanıcı veritabanına yazmadı.

## Sınırlar ve sonraki onay

Flutter seçim ekranları yok; beş yeni profilli tür kullanıma açılmadı.
Gerçek migration uygulanmadığından telefonda yeni katalog görünmez.
Katalog üyelikleri uygulama kodundan değiştirilemez; gelecekte yeni sürüm/kimlik
veya ayrıca incelenmiş migration ile güncellenmelidir. JSON seçilmiş set snapshot'ı
DB tarafında tek tek bölüm FK'si içermez; yalnız sunucu resolver'ı üretir ve
immutable hazırlık alanlarında saklanır. Profil ve katalog üyelikleri composite
FK ile korunur. Bu faz yeni skor/prediction veya dinî inanç bilgisi üretmez;
alternatif seçim yalnız cevaplanan soru setini temsil eder.
Auth/Google/UI/CI değiştirilmedi. Codemagic/GitHub Actions build başlatılmadı.

## Değişen dosyalar

- `backend/src/NetPusula.Api/ExamEndpoints.cs`
- `backend/src/NetPusula.Application/Exams/ExamDtos.cs`
- `backend/src/NetPusula.Application/Preparations/PreparationContracts.cs`
- `backend/src/NetPusula.Domain/Exam.cs`
- `backend/src/NetPusula.Domain/MockExam.cs`
- `backend/src/NetPusula.Domain/UserExam.cs`
- `backend/src/NetPusula.Infrastructure/Dashboard/DashboardService.cs`
- `backend/src/NetPusula.Infrastructure/DomainModelConfiguration.cs`
- `backend/src/NetPusula.Infrastructure/ExamSeed.cs`
- `backend/src/NetPusula.Infrastructure/Migrations/NetPusulaDbContextModelSnapshot.cs`
- `backend/src/NetPusula.Infrastructure/MockExams/MockExamService.cs`
- `backend/src/NetPusula.Infrastructure/NetPusulaDbContext.cs`
- `backend/src/NetPusula.Infrastructure/Preparations/PreparationService.cs`
- `backend/src/NetPusula.Infrastructure/Statistics/StatisticsService.cs`
- `backend/tests/NetPusula.Tests/CatalogMigrationTests.cs`
- `backend/tests/NetPusula.Tests/DatabaseTests.cs`
- `backend/tests/NetPusula.Tests/ExamCatalogTests.cs`
- `backend/tests/NetPusula.Tests/ScoringMigrationTests.cs`
- `backend/src/NetPusula.Domain/ExamProfile.cs`
- `backend/src/NetPusula.Infrastructure/ExamProfileSeed.cs`
- `backend/src/NetPusula.Infrastructure/Migrations/20261207160548_AddExamProfiles.Designer.cs`
- `backend/src/NetPusula.Infrastructure/Migrations/20261207160548_AddExamProfiles.cs`
- `backend/src/NetPusula.Infrastructure/Preparations/ExamProfileResolver.cs`
- `backend/tests/NetPusula.Tests/ExamProfileTests.cs`
- `backend/tests/NetPusula.Tests/ProfileMigrationTests.cs`
- `docs/exam-profile-phase-2-1-3.md`
