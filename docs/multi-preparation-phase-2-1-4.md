# Çoklu sınav hazırlığı — Faz 2.1.4

7 Aralık 2026. Durum: kullanıcı incelemesi için commit edilmeden bırakıldı.

## Önceki aşamanın güvenceye alınması

Faz 2.1.3'ün 26 dosyası `5fba49a` commit'iyle main'e kaydedilip origin/main'e
push edildi: `feat: add YKS exam catalogs and exam profile infrastructure`.
Önceki ios-native-a1.md, ui-ux-audit.md ve exam-catalog-expansion.md değişiklikleri
korundu ve commit dışında kaldı. Gizli .env/anahtar/build çıktısı eklenmedi.
Faz 2.1.4 commit/push edilmedi; CI build başlatılmadı.

## Mimari ve veri modeli

Bir kullanıcı çok sayıda saklanan UserExam hazırlığına sahip olabilir; her biri
kendi Exam/Profile, seçim snapshot'ı, hedefi, sınav tarihi ve deneme geçmişini taşır.
Aynı anda en fazla bir hazırlık seçilidir; hiç seçim olmaması geçerli durumdur.
Seçim sunucudaki UserExam satırında kalıcıdır; cihaz veya oturum belleğine bağlı değildir.

Mevcut `IsActive` sütunu uyumluluk için tutuldu: **seçili çalışma bağlamı** anlamına
gelir. Yeni `IsArchived` sütunu hazırlığın arşiv durumudur. IsActive=false artık
hazırlığın salt okunur/arşivlenmiş olduğu anlamına gelmez. DTO açık `isSelected`
ve `isArchived` alanları sunar. Eski kimlikler ve ilişkiler değiştirilmedi.

- Yeni hazırlık oluşturmak onu seçer; önceki hazırlığı yalnız seçimden çıkarır.
- Seçmek başka seçili hazırlığı aynı transaction içinde seçimden çıkarır.
- Arşivlemek seçimi kaldırır; başka hazırlık otomatik seçilmez.
- Geri yüklemek arşiv bayrağını kaldırır; otomatik seçmez. Ayrı select gerekir.
- Arşivlenmiş hazırlık seçilemez; önce restore gerekir.
- Arşivlenmiş hazırlık ve denemeleri okunabilir. Hedef güncelleme, yeni deneme,
  deneme düzenleme/silme için restore gerekir. Arşivleme hiçbir veri silmez.
- Seçili olmayan, arşivlenmemiş hazırlığın hedefi kimliğiyle güncellenebilir.
- Hedef limiti saklanan profil kapasitesinden veya mevcut profilsiz katalogdan gelir.
- Profil/sınav/seçenek seti hedef PUT ile değiştirilemez; geçmiş yeniden yorumlanmaz.

## Mükerrer hazırlık politikası

Aynı kullanıcı + ExamId + ExamProfileId + kanonik seçilmiş bölüm seti + ExamDate,
ayrı bir hazırlık dönemi olarak kabul edilir. Hedef net kimlik anahtarı değildir.

- Aynı anahtar ve aynı hedefle tekrar POST: mevcut arşivlenmemiş kayıt seçilir ve
  aynı ID döner. Yeni kayıt oluşmaz. Uyumluluk için başarılı POST HTTP 201 kalır.
- Aynı anahtar ama farklı hedef: 409; kullanıcı mevcut hazırlığın hedefini PUT ile
  değiştirmelidir. Sessiz hedef değişikliği veya mükerrer oluşturma yapılmaz.
- Aynı anahtarda arşivlenmiş kayıt: 409; restore açıkça istenir.
- Farklı sınav tarihi yeni döneme izin verir. Aynı tarihli farklı profil/dil veya
  alternatif seti bağımsız kapsamdır.
- Tarih güncellemesi başka kaydın dönem anahtarıyla çakışırsa 409.
- Geçmişten kalmış mükerrer kayıtlar silinmez/birleştirilmez. Tekrar POST'ta önce
  seçili, sonra en yeni mevcut kayıt tercih edilir.
- Eski verileri bozacak geniş bir unique dönem constraint'i eklenmedi. Yeni
  oluşturma/güncelleme işlemleri PostgreSQL kullanıcı satırı kilidi altında kontrol
  edilir; eşzamanlı tekrarlar tek kayıt üretir. Doğrudan DB yazımı bu servis
  politikasını atlayabileceğinden uygulama dışı yazımlar ayrıca kontrollü olmalıdır.

## API sözleşmeleri

Tüm hazırlık endpoint'leri JWT ile mevcut kullanıcıya aittir; client UserId vermez.
Başkasının ve olmayan kimliklerin yanıtı aynı 404'tür.

| Endpoint | Davranış |
|---|---|
| GET /api/user-exams | Kullanıcının tüm hazırlıkları; seçili, arşiv durumu, yeni tarih sırası |
| GET /api/user-exams/{id} | Sahiplik denetimli detay |
| GET /api/user-exams/active | Eski istemci için seçili hazırlık; yoksa 204 |
| GET /api/user-exams/selected | Aynı seçili hazırlık semantiğinin açık adlı karşılığı |
| POST /api/user-exams | Mevcut create + profil sözleşmesi, mükerrer dönem kontrolü |
| POST /api/user-exams/{id}/select | Arşivlenmemiş kaydı seçer |
| POST /api/user-exams/{id}/archive | Arşivler, seçiliyse seçimi boşaltır |
| POST /api/user-exams/{id}/restore | Arşivden çıkarır, seçmez |
| PUT /api/user-exams/{id} | Yalnız o hazırlığın hedef/tarihini günceller |

Hazırlık DTO'sunda mevcut alanlar korundu; `isSelected`, `isArchived`,
`transitionState`, `canCreateMock` eklendi. Archive/restore tekrarları güvenlidir.
Listede arşivlenmişler de vardır; kullanıcı geçmişini kaybetmez.

### Deneme yazma ve geriye uyumluluk

**Bilinçli zorunlu değişiklik:** `POST /api/mock-exams` artık JSON gövdesinde
`preparationId` ister. Eksikse 400, bulunmayan/başkasına aitse 404,
arşivli veya yapılandırması kapalıysa 409. Aktif hazırlığa sessiz fallback yoktur.
Örnek ek alan: `"preparationId": "<form açılırken alınan hazırlık ID>"`.

İstek açıkça verilen arşivlenmemiş hazırlığa yazar; o anda seçili olması şart
koşulmaz. Böylece A formu açıkken başka cihaz B'yi seçerse sonuç A'da kalır.
Kullanıcı satırı kilidi seçim/arşivleme ve deneme yazımını sıraya sokar. Arşivleme
önce tamamlanmışsa yazım reddedilir; yazım önce tamamlanırsa veri A'ya kaydedilip
ardından A arşivlenir. Hiçbir akışta veri B'ye kaydırılmaz.

PUT /api/mock-exams/{id} zaten sahiplik denetimli deneme kimliğiyle hedeflenir;
opsiyonel preparationId verilirse denemenin gerçek hazırlığıyla eşleşmelidir.
DELETE aynı deneme sahipliğini ve arşiv durumunu kontrol eder.
MockDetailDto'ya `preparationId` eklendi.

GET /api/mock-exams varsayılan olarak seçili hazırlığı listeler. Opsiyonel
`?preparationId=...` ile sahip olunan başka/arşivli hazırlığın geçmişi okunabilir;
page/pageSize sınırları korunur. Bu ID yetki kontrolünü atlamaz.

## İzolasyon, geçiş ve seçim yokluğu

Dashboard ve Statistics hâlâ JWT kullanıcısının tek seçili UserExam kaydından
scope alır. Mevcut repeatable-read sorgu yaklaşımı bir istekte tutarlı sonuç üretir;
seçimden sonra yeni istek yeni bağlamı getirir. Denemeler UserExamId ile bağlı kalır.
Bir hazırlığın hedefi veya profili başka hazırlığın grafiklerini değiştirmez.
Profil dışı bölüm ve çift alternatif girişinin mevcut reddi korunur.

Seçim yoksa /active ve /selected 204; dashboard/statistics ve varsayılan deneme
listesi mevcut 409/no-preparation davranışını korur. Liste üzerinden hazırlıklar
yine görülebilir. Açık hazırlık ID'siyle okuma/yazma kuralları seçimden bağımsızdır.

Eski aktif kayıt aynen seçili kalır. Eski inaktif kayıtlar arşivlenmez: artık
saklanan, seçili olmayan hazırlıklardır. Kullanıcı isterse seçebilir/arşivleyebilir.
Genel KPSS/YKS `SubtypeSelectionRequired`, profilsiz MSÜ/YDS
`ProfileSelectionRequired` durumunda kalır. Seçim yapmak alt tür/profil eşlemez;
`canCreateMock=false` ve yeni deneme reddi sürer. Hazır ama Flutter entegrasyonu
bekleyen profilli türlerin `ClientIntegrationRequired` yayın kapısı açılmadı.
Geçmiş denemeler ve snapshot'ları okunur; yeni profile otomatik taşınmaz.

## Migration ve veri güvenliği

Migration: `20261207162928_AddPreparationArchive`.

1. `UX_UserExams_OneActivePerUser` indeksi `UX_UserExams_OneSelectedPerUser`
   olarak yeniden adlandırılır. UserId üzerinde WHERE IsActive=TRUE unique
   filtresi değişmez; tek seçili kayıt DB düzeyinde korunur.
2. IsArchived boolean NOT NULL DEFAULT FALSE eklenir.
3. `NOT (IsArchived AND IsActive)` check constraint'i eklenir.

PostgreSQL SQL'i incelendi: indeks rename, sütun ekleme, check ekleme ve migration
history INSERT dışında işlem yok. Kullanıcı/hedef/deneme UPDATE, DELETE,
TRUNCATE, tablo yeniden oluşturma, kimlik değişimi veya net yeniden hesaplama yok.
İndeks rename mevcut seçili durumun korunmasına izin verir; seçili geçmiş backfill'i
gerekmez. Down arşiv anlamını kaybetmemek için engellendi; geri dönüş ayrı
incelenmiş forward migration gerektirir. SQL ignored backend/obj/multi-214.sql.
**Development veya Production migration uygulanmadı.** Mevcut backend çalışması
ve kullanıcı veritabanı değiştirilmedi.

## Doğrulama

| Kontrol | Sonuç |
|---|---|
| Backend Release derleme ve test | Son tam tekrar 285/285 geçti; 12 yeni vaka |
| Flutter 3.38.0 analyze | Temiz |
| Flutter 3.38.0 test | 251/251 geçti |
| İzole PostgreSQL migration + concurrency testi | 1/1 geçti |
| EF has-pending-model-changes | Model/migration uyumlu |
| git diff --check | Geçti; eski iOS belgesinde yalnız LF/CRLF bildirimi |

Release yapılandırması mevcut Development backend'in Debug DLL'lerine dokunmamak
için kullanıldı. Faz kapsamındaki 21 dosya stage edilmedi; önceki üç doküman
ayrıca korundu. Build/test logları ve SQL çıktıları ignored dizinlerde kaldı.

Yeni testler: çoklu dönem/duplicate, seçim, hedef izolasyonu, arşiv/restore,
seçili kaydı arşivleme/no-context, sahiplik ve anonim erişim, explicit write target,
profil dışı bölüm, TYT+AYT birlikte saklama, concurrent seçim, kalıcı seçim,
legacy KPSS/YKS/MSÜ/YDS geçiş durumu ve DB archived-selected constraint.

İzole PostgreSQL 16: netpusula-multi-test-214 / multi_test_214, yalnız
127.0.0.1:55449. Boştan bütün migration zinciri; önceki profile schema'da
sentetik ALES aktif/inaktif kayıtları, eski genel KPSS ve tarihsel sonuç;
son migration iki kez + idempotent script tekrarları. ID/hedef/sonuç/kesirli
snapshot ve eski seçili kayıt korundu; eski inaktifler arşivlenmedi.
Ayrı context'lerle dört eşzamanlı aynı dönem oluşturma tek ID üretti;
sekiz eşzamanlı seçim tek seçili kayıt bıraktı. Seçimle eşzamanlı explicit deneme
yazımı doğru eski hazırlıkta kaldı. Geçici container --rm ile kaldırıldı.
Mevcut container/volume kullanılmadı, gizli yerel bağlantı bilgileri okunmadı.

Geliştirme kontrollerinde iki eski test aynı döneme farklı hedefle yeni hazırlık
oluşturmayı beklediği için 409 aldı; testler farklı dönem tarihleriyle güncellendi.
Yeni testte dashboard mockExamCount / statistics attemptCount alan ayrımı düzeltildi.
Bir tam çalışmada mevcut auth startup testi OptionsValidationException yerine
ObjectDisposedException verdi (284/285). Tek başına tekrar geçti; Auth kodu ve
beklenen exception türü değiştirilmedi. Son tam tekrar sonucu yukarıdadır.

## Faz 2.1.5 Flutter entegrasyonu

- Mevcut hazırlık modeli ek seçim/arşiv/geçiş alanlarını okumalı.
- Hazırlık listesi, seç/geri yükle/arşiv eylemleri; seçili kayıt arşivlenince
  mevcut hazırlıkları gösteren boş seçim akışı eklenmeli.
- Eski genel KPSS/YKS ve profilsiz hazırlık için açık kullanıcı seçimi; eski
  ID/veriyi sessiz dönüştürme yok. Yeni hazırlık oluşturma/geçmişe erişim açıklanmalı.
- TYT/AYT/YDT/MSÜ/YDS profil/dil/alternatif seçimi tamamlandıktan sonra yayın kapısı
  ayrı onayla açılmalı; bu faz bunları listeye açmadı.
- Deneme formu açılışında preparationId'yi draft içinde sabitlemeli; POST'ta
  zorunlu göndermeli. Kaydetme anında global seçimi yeniden okuyup hedef değiştirmemeli.
- Edit/detail preparationId'yi korumalı; liste explicit scope desteklemeli.
- Seçim sonrası dashboard/statistics/goal/mock cache'leri merkezi geçersizleştirilmeli;
  provider/draft anahtarları preparationId içermeli, geç gelen eski yanıt korunmalı.
- Mükerrer 409 durumunda mevcut kaydı göster/seç/hedef düzenle/restore seçenekleri;
  farklı gerçek dönem için farklı sınav tarihi kullanılmalı.
- Backend/istemci birlikte dağıtılmalı: mevcut Flutter'ın eski deneme POST'u
  preparationId göndermediğinden bu backend'e geçince 400 alır. Eski davranışa
  fallback eklemek eşzamanlı seçim güvenliğini bozar. Bu fazda Flutter kaynaklarına
  dokunulmadı; mevcut Flutter testlerinin geçmesi yeni sözleşmenin cihazda hazır
  olduğu anlamına gelmez.

## Sınırlar

Listeleme henüz sayfalı değil; mevcut hazırlık DTO dönüştürmesi hazırlık başına
katalog/limit sorguları yapar. Büyük hazırlık arşivi için toplu projection/pagination
ayrı ölçümle geliştirilebilir. Aynı sınav/profil/set/tarihte iki ayrı hedef planı
bilinçli desteklenmez; ihtiyaç varsa gelecekte açık dönem adı/kimliği eklenebilir.
Bu politika geçmiş yılları korumayı engellemez. Auth/Google/UI ve CI değiştirilmedi.

## Değişen dosyalar

- `backend/src/NetPusula.Api/MockExamEndpoints.cs`
- `backend/src/NetPusula.Api/PreparationEndpoints.cs`
- `backend/src/NetPusula.Application/MockExams/MockExamContracts.cs`
- `backend/src/NetPusula.Application/Preparations/PreparationContracts.cs`
- `backend/src/NetPusula.Domain/UserExam.cs`
- `backend/src/NetPusula.Infrastructure/DomainModelConfiguration.cs`
- `backend/src/NetPusula.Infrastructure/Migrations/NetPusulaDbContextModelSnapshot.cs`
- `backend/src/NetPusula.Infrastructure/MockExams/MockExamService.cs`
- `backend/src/NetPusula.Infrastructure/Preparations/PreparationService.cs`
- `backend/tests/NetPusula.Tests/DashboardTests.cs`
- `backend/tests/NetPusula.Tests/ExamCatalogTests.cs`
- `backend/tests/NetPusula.Tests/ExamProfileTests.cs`
- `backend/tests/NetPusula.Tests/MockExamTests.cs`
- `backend/tests/NetPusula.Tests/PreparationTests.cs`
- `backend/tests/NetPusula.Tests/ScoringModeTests.cs`
- `backend/tests/NetPusula.Tests/StatisticsTests.cs`
- `backend/src/NetPusula.Infrastructure/Migrations/20261207162928_AddPreparationArchive.Designer.cs`
- `backend/src/NetPusula.Infrastructure/Migrations/20261207162928_AddPreparationArchive.cs`
- `backend/tests/NetPusula.Tests/MultiPreparationMigrationTests.cs`
- `backend/tests/NetPusula.Tests/MultiPreparationTests.cs`
- `docs/multi-preparation-phase-2-1-4.md`
