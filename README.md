# ABAP Bilgi Bankası — Kişisel Not Uygulaması

**Amaç:** Notu yaz → kategorisini seçip kaydet → başlık/açıklama/kod/etikette ara.

ASP.NET Core MVC (.NET 10) + Entity Framework Core + SQLite. Yedekler OneDrive'a gider.

## Kurulum (Windows)

1. [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) yükle. Başka bir şey kurmak gerekmez (veritabanı SQLite, uygulamayla birlikte gelir).
2. Terminalde bu klasöre git ve çalıştır:

   ```powershell
   dotnet restore
   dotnet run --urls "http://localhost:5168"
   ```

3. Tarayıcıda **http://localhost:5168** adresine gir. Uygulama ilk çalıştırmada veritabanını ve 12 kategoriyi (10 ABAP konusu + SAP BTP + Projeler) oluşturur.

Veritabanı tek bir dosyadır: `%LOCALAPPDATA%\ABAPKnowledgeBase\abap-notlar.db`. Yeri değiştirilecekse `appsettings.Local.json.example` dosyasına bak. Bu dosya OneDrive klasörüne konmamalı: açıkken senkronlanırsa bozulabilir. OneDrive'a sadece yedekler gider.

> **Not verisi bu repoda yok.** Notlar, resimler, yedekler ve içe aktarma çıktıları kişisel olduğu için `.gitignore` ile dışarıda tutulur; uygulama boş bir veritabanıyla başlar.

## OneNote notlarını içe aktarma

Notlar masaüstü OneNote'tan (resimler ve resimlerin OCR metni dahil) aktarılır. OneNote'ta aktarılacak not defterleri açık olmalı.

1. Dışa aktar (her sayfa `ImportData/onenote/pages/` altına XML olarak yazılır):

   ```powershell
   powershell -ExecutionPolicy Bypass -File scripts\Export-OneNote.ps1
   ```

2. Önizle (veritabanına dokunmaz):

   ```powershell
   dotnet run -- --import-onenote
   ```

   `ImportData/onenote/onizleme.md` her sayfanın kategorisini ve nedenini, `onizleme-govdeler.txt` dönüştürülmüş metni gösterir. ⚠ işaretli satırlarda bölüm ile içerik çelişiyor.
   Kategoriler `ImportData/onenote-kategoriler.json` ile belirlenir (ilk seferde `onenote-kategoriler.example.json` dosyasını bu adla kopyala). Öncelik sırası: `"defter/bölüm/başlık"`, sonra `"defter/bölüm"`, sonra `"defter/*"`. Boş değer verilen veya listede olmayan sayfalar `ABAP Temelleri` kategorisine düşer (önizlemede `VARSAYILAN (eşleme yok)` yazar).

3. Uygula:

   ```powershell
   dotnet run -- --import-onenote --apply
   ```

   Mevcut notlar `ImportData/yedek/` altına JSON olarak yedeklenir, **veritabanı silinip yeniden kurulur** ve OneNote sayfaları eklenir.

### Sadece eksikleri ekleme

OneNote'a sonradan eklenen sayfaları, mevcut notlara dokunmadan almak için:

```powershell
dotnet run -- --import-onenote --add          # önizleme, veritabanına dokunmaz
dotnet run -- --import-onenote --add --apply  # eksikleri ekler
```

Var olan notlar, sıralamalar ve firmalar değişmez; yeni sayfalar kategorilerinin sonuna eklenir. Projeler'e giden sayfalar firmalarına eklenir; firma yoksa oluşturulur (büyük/küçük harf farkı gözetilmez). Birebir aynı başlık ve içeriğe sahip sayfalar ikinci kez eklenmez. OneNote'ta sonradan değişen sayfaların üzerine yazılmaz, önizlemede listelenir (içi boş olan notlar doldurulur). Sitede düzenlenmemiş olduklarından eminsen `--update-changed` ile OneNote'taki güncel hâlleri alınır (kategori, firma, etiket ve sıra korunur).

Eşlemede `"__ATLA__"` değeri o sayfa, bölüm veya bölüm grubunu (`"defter/grup/*"`) tamamen dışarıda bırakır. `"Projeler:Firma"` değeri sayfaları Projeler'de o firmaya ekler (ör. `"zonte/MOROCCO-FAS/*": "Projeler:MOROCCO-FAS"`); sadece `"Projeler"` yazılırsa firma OneNote bölüm adıdır.

Not gövdesinde ```` ``` ```` satırları arası kod bloğu, tek başına `[resim:N]` satırı notun N. resmi olarak gösterilir.

## Özellikler

- Not ekleme, düzenleme, silme (onaylı), listeleme ve detay görüntüleme
- Üç kolonlu okuma ekranı (kategoriler, sayfalar, not); düzenleme ve yeni not sağ panelde açılır (bir kategori/firmadayken "+ Yeni Not" o kategori ve firma seçili gelir)
- Tablo yapıştırma: Gemini'den, web sayfasından ya da Excel'den kopyalanan tablo açıklama kutusunda `| a | b |` satırlarına çevrilir, okurken tablo olarak görünür (elle de yazılabilir: ilk satır başlık, ikinci satır `|---|---|`); tablo açıklama kutusunun içinde de gerçek tablo olarak durur: hücreler yerinde düzenlenir (Enter alt hücre, Tab sonraki hücre), tablonun üstündeki düğmelerle satır/sütun eklenir-silinir, tablo yazıya çevrilir ya da silinir
- Açıklama boş bırakılabilir: not sadece kod bloğundan (ya da resimden) oluşabilir
- Notlara resim: "Resim ekle" ile seç, ekran görüntüsünü açıklama kutusuna yapıştır (Ctrl+V) veya sürükle-bırak; resim imlecin olduğu yere `[resim:N]` satırı olarak girer. Düzenlemede resimler önizlenir ve silinebilir (PNG/JPEG/GIF/WEBP/BMP, en fazla 10 MB)
- Etiketler isteğe bağlı: metinde geçmeyen ama aramak isteyeceğin anahtarlar için (program/Tcode adı, proje, modül). Aramada etiket eşleşmesi metinden önde sıralanır ve arama sonuçlarında etiket filtresi olur
- Projeler kategorisinde firmalar sayfa listesinde açılır-kapanır gruplardır (başta kapalı, firmaya tıklayınca sayfaları açılır; açılanlar hatırlanır). Firmanın yanındaki ⚙ ayarlarını (ad, ZIP, silme) açar; bir sayfayı başka firmanın başlığına sürükleyince o firmaya geçer. Yeni firma da bu listenin üstünden eklenir
- Proje canlıya geçince: Projeler › firmanın ⚙ simgesi › ayarlar › **Sayfaları dışa aktar (ZIP)** (sayfalar, resimler, kodlar ve ipuçları; uygulama olmadan tarayıcıda açılır + `notlar.json`). Sonra **Firmayı sayfalarıyla sil** (firma adını yazarak onaylanır)
- Sayfa listesinde çoklu seçim: Shift+tık aralık, Ctrl+tık tek tek; seçililerden biri sürüklenince hepsi birlikte sıralanır, alt kategoriye ya da soldaki kategoriye taşınır (Esc: seçimi kaldır)
- Sayfaları sürükle-bırak ile sıralama; bir sayfayı soldaki kategorilerden birinin üstüne bırakınca oraya taşınır, ekran olduğu yerde kalır. "Alt kategoriler" ekranında notlar soldaki alt kategorinin üstüne sürüklenip bırakılarak yerleştirilir; satırlara tıklayıp (Shift+tık aralık) birden çok not birlikte sürüklenebilir (hemen kaydedilir; alt kategori adı/yenisi/silme Kaydet ile). Sayfa listesindeki alt kategori grupları başlığa tıklanınca açılıp kapanır; kapalı gruplar tarayıcıda hatırlanır, açık notun grubu hep açık gelir
- OneNote'tan resimleriyle aktarım; resimlerdeki yazıda (OCR) arama
- Açık / koyu tema
- 10 ABAP kategorisi + SAP BTP + Projeler
- Teknik sembolleri de (`?=`, `VALUE #(`) arayan arama: en ilgili sonuç üstte (başlık > etiket > kod > metin > resimdeki yazı), her sonuçta vurgulu pasaj, kategori ve etiket filtreleri; açılan notta eşleşmeler işaretlenir
- Fosforlu kalem: notta, düzenleme kutularında, yapışkan notlarda ve ipuçlarında metni fareyle seçince balon çıkar; sarı (`⟦ ⟧`), kırmızı (`⟪ ⟫`) vurgu ya da alt çizgi (`⟬ ⟭`; editörde Ctrl+U, okurken U) eklenir, "Kaldır" ile silinir
- Yapışkan notlar sütunu: açık notun ipuçları yapışkan notların altında durur; kenarı sürüklenerek genişlik ayarlanır (çift tık varsayılan 288 px), ⇄ ile sola/sağa alınır
- Sayfa düzeni: okuma ekranındaki sütunlar (Kategoriler, Sayfalar, not) üstteki ⠿ tutamaçla sürüklenip yer değiştirir, kenarlarından genişletilir; düzen tarayıcıda hatırlanır (⠿ çift tık: sıfırla)
- Tablo sütun genişliği: açıklama kutusundaki tabloda iki sütunun arasındaki çizgi sürüklenir (çift tık: eşitle); genişlik `|---|` satırındaki tire sayısıyla saklanır, okurken de öyle görünür
- Arama kabul testi: uygulama açıkken `powershell -ExecutionPolicy Bypass -File scripts\Test-Search.ps1` → `tests/arama-testleri.json`'daki sorgularda beklenen not ilk 5'te mi ölçer
- Etiketler ve kaynaklar ayrı tablolarda: bir etiket birçok notta kullanılır; kaynak OneNote bölümü (`OneNote: defter › bölüm`), dosya adı veya web adresidir, formda metin olarak girilir. `https://...` ya da `www.` ile başlayan kaynak notta tıklanabilir link olur (yeni sekmede açılır)
- 📌 Yapışkan Notlar: OneNote'taki gibi her sayfanın sağında, üst menünün altında sabit bir sütun (kartlarda renkli üst şerit; renk noktaları kartın üstüne gelince görünür); ABAP notlarından ayrı, aktivite ve yapılacak notları için. Yazdıkça kaydedilir; 6 renk, ✓ tamamlandı (sona iner), ⠿ ile sürükleyip sıralama. ⇥ ile kapatılır (kenarda 📌 sekmesi kalır, seçim hatırlanır); 1200 pikselden dar ekranda kapalı başlar, 📌 ile içeriğin üstüne açılır. Notlar veritabanında durur, yedekle diğer bilgisayara da geçer
- 404 / hata durumunda uygulamanın kendi hata sayfası
- Otomatik yedek: günlük + not kaydedince + kapanışta; son 14 gün yerelde ve OneDrive'da; iki bilgisayar arasında otomatik aktarım
- Kod Pratiği: kolaydan zora 50 ABAP problemi (aşağıda)

## Kod Pratiği

Menüdeki **Kod Pratiği** (`/Pratik`, işlem kodu `ZKOD`) HackerRank tarzı ABAP problemleridir: 50 problem, kolaydan zora (1–18 kolay, 19–36 orta, 37–50 zor). Problemler notlardan üretilmez; `Services/PracticeBank.cs` içinde elle yazılmıştır.

- **Akış:** problemi oku → kodu editörde kendin yaz → **Gönder** (Ctrl+Enter) → kontrol listesi ve örnek çözüm açılır → yüzde kaçını çözdüğünü sürgüyle ya da sayı yazarak gir (%100 = çözüldü). ABAP bu bilgisayarda çalıştırılamadığı için otomatik test yoktur; kontrol listesi sadece kodda beklenen parçaları arar.
- **Kendin yaz:** editörde yapıştırma ve sürükle-bırak kapalıdır. Tab / Shift+Tab girinti, Enter önceki satırın girintisini korur.
- **Taslak:** yazdıkça kaydedilir (Ctrl+S hemen kaydeder). Gönderdikten sonra kod kilitlenir; **↺ Yeniden dene** ile düzenlemeye açılır, **Sıfırdan başla** kodu siler.
- **İlerleme:** listede toplam ve seviye başına çözülen sayısı; filtreler: Kolay / Orta / Zor / Çözülmemiş. İlerleme veritabanında (`PracticeProgress`) durur, yedekle diğer bilgisayara da geçer.
- **Yeni problem eklemek:** `PracticeBank.All` listesinin sonuna yeni numarayla ekle (51, 52, …); mevcut numaraları değiştirme, ilerleme numaraya bağlıdır.

Eski **Günün Quiz'i** sayfası kaldırıldı. `QuizDays` / `QuizQuestions` / `NoteReviews` tabloları eski veriler kaybolmasın diye veritabanında duruyor.

## Yedekleme ve iki bilgisayar

OneNote'tan aktarım bitince notlar **doğrudan bu siteye** yazılacak; veritabanı notların tek kopyası olur. Site iki bilgisayarda kullanılıyor ama **asla aynı anda açık olmuyor**. Buna göre:

| Konu | Seçim | Neden |
|---|---|---|
| Veritabanı | **SQLite**, her bilgisayarda yerel tek dosya | Kurulum yok, internetsiz çalışır. Yedek = dosyanın kopyası, geri yükleme = dosyayı değiştirmek. Kişisel not uygulaması için SQL Server gereğinden ağırdı (her bilgisayara kurulum, servis izinleri). Bulut veritabanı (Azure SQL) ücretsiz katmanda bile abonelik ve fatura riski getirir; iki bilgisayar aynı anda açık olmadığı için gerek yok. |
| Bulut | **OneDrive** | Windows'ta yerleşik, ek kurulum / API anahtarı yok. 5 GB ücretsiz alan 14 yedek için fazlasıyla yeter. Silinen dosya için geri dönüşüm kutusu ve sürüm geçmişi var. |

### Nasıl çalışır

- **Yedek ne zaman alınır:** her gün ilk açılışta, not kaydettikten 1 dk sonra (art arda kayıtlar tek yedek olur) ve site kapanırken (yedeklenmemiş değişiklik varsa).
- **Nereye:** `Backups/ABAPKnowledgeBase-yyyyMMdd.db` ve OneDrive'da `ABAPKnowledgeBase-Yedekler/`. Günün dosyası gün içinde güncellenir; yerelde ve OneDrive'da **son 14 gün** tutulur. Her yedek kendi başına açılabilen tam bir SQLite veritabanıdır.
- **Diğer bilgisayara geçince:** site açılırken OneDrive'daki `son-yedek.json` okunur. Diğer bilgisayar daha yeni yedek bıraktıysa önce o yedek buraya yüklenir, sonra site açılır. Kendiliğinden olur.
- **İki tarafta da değişiklik varsa** (ör. bir bilgisayarda yedek OneDrive'a çıkmadan diğerinde not yazıldı): site hiçbir şeyi ezmeden açılmaz ve hangisinin kalacağını sorar:

  ```powershell
  dotnet run -- --restore-from-cloud   # diğer bilgisayarınki kalsın (buradakinin kopyası Backups\oncesi-... olarak saklanır)
  dotnet run -- --keep-local           # bu bilgisayarınki kalsın (OneDrive'a yazılır)
  ```

- **OneDrive senkronu bitmemişse** site açılmaz, "henüz tam inmemiş" der. Birkaç dakika sonra tekrar aç.
- **Boş veritabanı OneDrive'a hiç gönderilmez.** Yeni kurulmuş, henüz notu olmayan bir bilgisayar diğerinin yedeğini ezemez.
- Yedek hatası siteyi durdurmaz, konsola yazılır.

### Kurallar

1. **Siteyi Ctrl+C ile kapat.** Kapanış yedeği bu sırada alınır ("pencereyi kapatma" yazısı görünür). Pencereyi X ile kapatırsan son 1 dakikadaki değişiklik bir sonraki açılışa kalabilir.
2. **Geçmeden önce OneDrive'ın senkronladığından emin ol** (görev çubuğundaki OneDrive simgesi "güncel").
3. Siteyi iki bilgisayarda aynı anda açma.

### SQL Server'dan SQLite'a geçiş (bir kez, notların olduğu bilgisayarda)

1. `git pull`
2. `dotnet run`. SQLite boş olduğu ve bu bilgisayarda eski `.\SQLEXPRESS` veritabanı bulunduğu için notlar, firmalar, resimler, etiketler ve kaynaklar kendiliğinden SQLite'a kopyalanır. Eski veritabanında etiket/kaynak ister metin sütunlarında ister ayrı tablolarda olsun aktarılır. Konsolda her tablo için `SQL Server: N  SQLite: N ✓` satırları (etiketli ve kaynaklı not sayıları dahil) ve hemen ardından `Bulut kopyası çıkarıldı` görünür.
3. Diğer bilgisayarda: OneDrive senkronlanınca `git pull` + `dotnet run` yap, notlar kendiliğinden gelir.

SQL Server'daki veriye dokunulmaz (sadece okunur); bir şey ters giderse eski hâl orada durur. Aktarım elle de çalıştırılabilir: `dotnet run -- --import-sqlserver`. SQLite'ta not varsa ikinci kez aktarmaz. Kaynak bağlantı: `appsettings.json` → `ConnectionStrings:SqlServer`. Geçiş oturduktan sonra SQL Server kaldırılabilir.

### Elle komutlar

```powershell
dotnet run -- --backup                     # hemen yedek al, OneDrive'a kopyala ve çık
dotnet run -- --restore-from-cloud         # OneDrive'daki son yedeği yükle
dotnet run -- --restore "C:\yol\ABAPKnowledgeBase-20261113.db"  # belirli bir günün yedeğini yükle
```

Bir yedeği yüklemeden önce mevcut veritabanının kopyası her zaman `Backups/oncesi-...db` olarak alınır.

```json
"Backup": { "Enabled": true, "KeepLastN": 14, "LocalFolder": "Backups", "CloudFolder": "", "CloudFolderName": "ABAPKnowledgeBase-Yedekler" }
```

`CloudFolder` boşsa OneDrive klasörü otomatik bulunur. Google Drive / Dropbox kullanacaksan senkron klasörün tam yolunu buraya yaz.

### OneNote'tan geçiş

OneNote'tan son aktarımı yaptıktan sonra `appsettings.json` → `"OneNote": { "ImportEnabled": false }` yap. Bundan sonra `--import-onenote` hiçbir şey yapmaz.

Açık olsa bile tam aktarım (`--import-onenote --apply`, veritabanını silip OneNote'tan yeniden kurar), sitede yazılmış (OneNote'tan gelmeyen) not varsa durur; `--force` olmadan silmez. Eksikleri eklemek için `--add --apply` kullanılabilir. Veritabanına yazan her aktarımdan önce tam yedek alınır.

## Veri modeli

| Tablo | İçerik |
|---|---|
| Notes | Başlık, metin, kod, kategori, firma, kaynak + sayfa no, sıra, tarihler |
| Categories | 10 ABAP kategorisi + SAP BTP + Projeler |
| Companies | Projeler kategorisindeki firmalar |
| Tags / NoteTags | Etiketler ve not–etiket bağlantıları (çoka çok) |
| Sources | Kaynaklar: OneNote defter + bölüm, dosya adı veya web adresi |
| NoteSources | Not–kaynak bağlantısı: bir notun birden çok kaynağı, her biri sırası ve sayfa numarasıyla |
| NoteImages | Resimler ve resimlerden okunan yazı (OCR) |
| NoteTips | Nota özel ipuçları (okuma/düzenleme ekranında sağdaki yapışkan notlar sütununda, notların altında) |
| PracticeProgress | Kod pratiği: problem başına yazılan kod, durum (taslak / gönderildi / çözüldü / çözülemedi), deneme sayısı |
| QuizDays / QuizQuestions | Eski quiz sayfasının verileri (sayfa kaldırıldı, veriler duruyor) |
| NoteReviews | Her notun aralıklı tekrar kutusu ve sonraki tekrar tarihi |
| StickyNotes | Yapışkan notlar: metin, renk, tamamlandı, panodaki sıra |

## Bilinçli sınırlamalar

- Bu bir **yerel prototip**: **kullanıcı girişi yok, internete açma**.
- Kategori önerisi yok; kategoriyi formda elle seçersin.
- Arama her notta "içinde geçiyor mu" kontrolüyle çalışır (büyük/küçük harf ve İ/ı farkı gözetmez), en fazla 1000 aday not inceler. Not sayısı on binlere çıkarsa SQLite FTS5 tam metin aramasına geçilmeli.
- Veritabanı şeması EF Core migration'larıyla (`Data/Migrations`) yönetilir ve uygulama açılırken otomatik güncellenir. Modele alan eklersen: `dotnet ef migrations add <Ad> --configuration Release --output-dir Data/Migrations` (araç `dotnet tool restore` ile kurulur; uygulama açıkken `bin/Debug` kilitli olduğu için Release kullanılır).

## Örnek test

Sitede `?=` veya `CL_GUI_ALV_GRID` araması yaparak test edebilirsin.
