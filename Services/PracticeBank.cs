namespace ABAPKnowledgeBase.Services;

// Kod pratiği problemi (HackerRank tarzı, ABAP). Kod bu bilgisayarda çalıştırılamadığı için otomatik test yok:
// kullanıcı kodunu yazıp gönderir, Checks (yazılan kodda aranan parçalar, sadece ipucu) ve örnek çözüm açılır, kendisi işaretler.
// No kalıcı kimliktir (ilerleme No ile tutulur): yeni problemler sona eklenir, mevcut numaralar değiştirilmez.
public sealed record PracticeProblem(int No, string Level, string Topic, string Title, string Statement, string? Given, string Example,
 string Solution, (string Label, string Pattern)[] Checks, string? Hint = null);

public static class PracticeBank {
 public const string Easy = "Kolay", Medium = "Orta", Hard = "Zor";
 public static readonly string[] Levels = [Easy, Medium, Hard];

 public static PracticeProblem? Find(int no) => All.FirstOrDefault(p => p.No == no);

 // Sıra kolaydan zora: 1–18 kolay, 19–36 orta, 37–50 zor.
 public static readonly PracticeProblem[] All = [
  // ---------------- KOLAY ----------------
  new(1, Easy, "Temel", "Merhaba ABAP",
   "Ekrana Merhaba ABAP! yazan bir program yaz.",
   null,
   "Çıktı:\nMerhaba ABAP!",
   """
   WRITE 'Merhaba ABAP!'.
   """,
   [("WRITE ile çıktı", @"\bWRITE\b")]),

  new(2, Easy, "Temel", "İki sayının toplamı",
   "Seçim ekranından iki tam sayı al ve toplamlarını `a + b = toplam` biçiminde yaz.",
   """
   PARAMETERS: p_a TYPE i,
               p_b TYPE i.
   """,
   "Girdi: p_a = 3, p_b = 4\nÇıktı:\n3 + 4 = 7",
   """
   DATA(lv_sum) = p_a + p_b.
   WRITE |{ p_a } + { p_b } = { lv_sum }|.
   """,
   [("p_a + p_b toplamı", @"p_a\s*\+\s*p_b"), ("Çıktı", @"\bWRITE\b")]),

  new(3, Easy, "Koşullar", "Tek mi, çift mi?",
   "Girilen sayının tek mi çift mi olduğunu yaz.",
   "PARAMETERS p_n TYPE i.",
   "Girdi: p_n = 7\nÇıktı:\n7 tek\n\nGirdi: p_n = 10\nÇıktı:\n10 çift",
   """
   IF p_n MOD 2 = 0.
     WRITE |{ p_n } çift|.
   ELSE.
     WRITE |{ p_n } tek|.
   ENDIF.
   """,
   [("MOD 2", @"MOD\s+2"), ("IF / ELSE", @"\bIF\b[\s\S]*\bELSE\b")],
   "Bir sayı 2'ye bölündüğünde kalan 0 ise çifttir. ABAP'ta kalan MOD ile alınır."),

  new(4, Easy, "Koşullar", "Üç sayının en büyüğü",
   "Üç tam sayıdan en büyüğünü bul ve yaz. Hazır fonksiyon kullanmadan, IF ile çöz.",
   """
   PARAMETERS: p_a TYPE i,
               p_b TYPE i,
               p_c TYPE i.
   """,
   "Girdi: p_a = 12, p_b = 45, p_c = 7\nÇıktı:\nEn büyük: 45",
   """
   DATA(lv_max) = p_a.
   IF p_b > lv_max.
     lv_max = p_b.
   ENDIF.
   IF p_c > lv_max.
     lv_max = p_c.
   ENDIF.
   WRITE |En büyük: { lv_max }|.

   " Kısa yol (7.02+): DATA(lv_max) = nmax( val1 = p_a val2 = p_b val3 = p_c ).
   """,
   [("Karşılaştırma (>)", @">"), ("IF", @"\bIF\b")]),

  new(5, Easy, "Döngüler", "1'den N'e kadar toplam",
   "1'den N'e kadar olan sayıların toplamını DO döngüsüyle hesapla.",
   "PARAMETERS p_n TYPE i.",
   "Girdi: p_n = 10\nÇıktı:\nToplam: 55",
   """
   DATA lv_sum TYPE i.
   DO p_n TIMES.
     lv_sum = lv_sum + sy-index.
   ENDDO.
   WRITE |Toplam: { lv_sum }|.
   """,
   [("DO ... TIMES", @"DO\s+\w+\s+TIMES"), ("sy-index", @"sy-index"), ("ENDDO", @"ENDDO")],
   "DO n TIMES döngüsünde sy-index 1'den n'e kadar artar. (Kontrol: n * (n + 1) / 2.)"),

  new(6, Easy, "Döngüler", "Faktöriyel",
   "N! (N faktöriyel) değerini hesapla. 0! = 1 olmalı. N en fazla 20.",
   "PARAMETERS p_n TYPE i.",
   "Girdi: p_n = 5\nÇıktı:\n5! = 120",
   """
   DATA lv_fact TYPE int8 VALUE 1.
   DO p_n TIMES.
     lv_fact = lv_fact * sy-index.
   ENDDO.
   WRITE |{ p_n }! = { lv_fact }|.
   """,
   [("Başlangıç değeri 1", @"VALUE\s+1|=\s*1\s*\."), ("Çarpma döngüsü", @"\*\s*sy-index|sy-index\s*\*")],
   "i tipi 12!'den sonra taşar; int8 ya da p tipi kullan. DO 0 TIMES hiç dönmez, böylece 0! = 1 kalır."),

  new(7, Easy, "Döngüler", "Çarpım tablosu",
   "Girilen sayının 1'den 10'a kadar çarpım tablosunu her satıra bir işlem olacak şekilde yaz.",
   "PARAMETERS p_n TYPE i.",
   "Girdi: p_n = 7\nÇıktı:\n7 x 1 = 7\n7 x 2 = 14\n...\n7 x 10 = 70",
   """
   DO 10 TIMES.
     WRITE / |{ p_n } x { sy-index } = { p_n * sy-index }|.
   ENDDO.
   """,
   [("DO 10 TIMES", @"DO\s+10\s+TIMES"), ("Yeni satır (WRITE /)", @"WRITE\s*:?\s*/")],
   "WRITE / her çıktıyı yeni satırda başlatır. String şablonunun içinde { p_n * sy-index } gibi hesap yapılabilir."),

  new(8, Easy, "Döngüler", "FizzBuzz",
   "1'den N'e kadar sayıları yaz; 3'e bölünenler yerine Fizz, 5'e bölünenler yerine Buzz, ikisine de bölünenler yerine FizzBuzz yaz.",
   "PARAMETERS p_n TYPE i.",
   "Girdi: p_n = 15\nÇıktı:\n1\n2\nFizz\n4\nBuzz\nFizz\n7\n8\nFizz\nBuzz\n11\nFizz\n13\n14\nFizzBuzz",
   """
   DO p_n TIMES.
     DATA(lv_i) = sy-index.
     IF lv_i MOD 15 = 0.
       WRITE / 'FizzBuzz'.
     ELSEIF lv_i MOD 3 = 0.
       WRITE / 'Fizz'.
     ELSEIF lv_i MOD 5 = 0.
       WRITE / 'Buzz'.
     ELSE.
       WRITE / lv_i.
     ENDIF.
   ENDDO.
   """,
   [("MOD 15 (ya da 3 ve 5 birlikte)", @"MOD\s+15|MOD\s+3[\s\S]*AND[\s\S]*MOD\s+5"), ("ELSEIF ya da COND", @"ELSEIF|COND")],
   "Önce 15'i (hem 3 hem 5) kontrol et; yoksa 3'e bölünen 15 'Fizz' çıkar."),

  new(9, Easy, "Koşullar", "Artık yıl",
   "Girilen yılın artık yıl olup olmadığını yaz. Kural: 4'e bölünür ama 100'e bölünmez, ya da 400'e bölünür.",
   "PARAMETERS p_year TYPE i.",
   "Girdi: p_year = 2024 → Artık yıl\nGirdi: p_year = 1900 → Artık yıl değil\nGirdi: p_year = 2000 → Artık yıl",
   """
   IF ( p_year MOD 4 = 0 AND p_year MOD 100 <> 0 ) OR p_year MOD 400 = 0.
     WRITE 'Artık yıl'.
   ELSE.
     WRITE 'Artık yıl değil'.
   ENDIF.
   """,
   [("MOD 4", @"MOD\s+4\b"), ("MOD 100", @"MOD\s+100"), ("MOD 400", @"MOD\s+400")]),

  new(10, Easy, "Metin", "Uzunluk ve büyük harf",
   "Girilen metnin karakter sayısını ve büyük harfe çevrilmiş hâlini yaz.",
   "PARAMETERS p_text TYPE c LENGTH 50 LOWER CASE.",
   "Girdi: p_text = 'abap öğreniyorum'\nÇıktı:\nUzunluk: 16\nBüyük harf: ABAP ÖĞRENIYORUM",
   """
   DATA(lv_len) = strlen( p_text ).
   WRITE: / |Uzunluk: { lv_len }|,
          / |Büyük harf: { to_upper( p_text ) }|.
   """,
   [("strlen( )", @"strlen\s*\("), ("to_upper( ) ya da TRANSLATE", @"to_upper\s*\(|TRANSLATE[\s\S]*UPPER")],
   "strlen( ) C alanının sondaki boşluklarını saymaz."),

  new(11, Easy, "Metin", "Metni ters çevir",
   "Girilen metni ters çevirip yaz. reverse( ) fonksiyonunu kullanma, karakter karakter döngüyle yap. Kelime arasındaki boşluklar da korunmalı.",
   "PARAMETERS p_text TYPE c LENGTH 50 LOWER CASE.",
   "Girdi: p_text = 'Merhaba Dünya'\nÇıktı:\naynüD abahreM",
   """
   DATA lv_rev TYPE string.
   DATA(lv_len) = strlen( p_text ).
   DO lv_len TIMES.
     DATA(lv_pos) = lv_len - sy-index.
     lv_rev = lv_rev && substring( val = p_text off = lv_pos len = 1 ).
   ENDDO.
   WRITE lv_rev.
   """,
   [("Döngü (DO / WHILE)", @"\bDO\b|\bWHILE\b"), ("reverse( ) kullanılmıyor", @"^(?![\s\S]*reverse\s*\()"), ("Karakter okuma", @"substring\s*\(|\+\s*\w+\s*\(\s*1\s*\)")],
   "C alanından p_text+lv_pos(1) ile alınan tek karakter boşluksa && birleştirmede kaybolur; substring( ) string döndürdüğü için boşluğu korur."),

  new(12, Easy, "Metin", "Sesli harf sayısı",
   "Metindeki sesli harfleri (a e ı i o ö u ü, büyük/küçük fark etmez) say.",
   "PARAMETERS p_text TYPE c LENGTH 50 LOWER CASE.",
   "Girdi: p_text = 'Kod yazmak güzel'\nÇıktı:\nSesli harf: 5",
   """
   DATA lv_count TYPE i.
   DATA(lv_text) = to_lower( p_text ).
   DATA(lv_len) = strlen( lv_text ).
   DO lv_len TIMES.
     DATA(lv_ch) = substring( val = lv_text off = sy-index - 1 len = 1 ).
     IF lv_ch CA 'aeıioöuü'.
       lv_count = lv_count + 1.
     ENDIF.
   ENDDO.
   WRITE |Sesli harf: { lv_count }|.
   """,
   [("Küçük harfe çevirme", @"to_lower\s*\(|TRANSLATE[\s\S]*LOWER"), ("Sesli harf kontrolü (CA / regex)", @"\bCA\b|regex|pcre"), ("Sayaç", @"\+\s*1")],
   "CA (contains any) operatörü: soldaki karakter sağdaki listede varsa doğrudur."),

  new(13, Easy, "Metin", "Palindrom",
   "Metin boşluklar ve büyük/küçük harf yok sayıldığında tersten de aynı okunuyorsa 'Palindrom', değilse 'Palindrom değil' yaz. Bu soruda reverse( ) serbest.",
   "PARAMETERS p_text TYPE c LENGTH 50 LOWER CASE.",
   "Girdi: p_text = 'Ey Edip Adanada pide ye'\nÇıktı:\nPalindrom",
   """
   DATA(lv_clean) = to_lower( replace( val = p_text sub = ` ` with = `` occ = 0 ) ).
   IF lv_clean = reverse( lv_clean ).
     WRITE 'Palindrom'.
   ELSE.
     WRITE 'Palindrom değil'.
   ENDIF.
   """,
   [("Boşlukları silme", @"replace\s*\(|CONDENSE[\s\S]*NO-GAPS"), ("Küçük harf", @"to_lower|LOWER"), ("Ters ile karşılaştırma", @"reverse\s*\(")],
   "replace( ... occ = 0 ) bütün tekrarları değiştirir. CONDENSE ... NO-GAPS da boşlukları siler."),

  new(14, Easy, "İç tablolar", "Toplam ve ortalama",
   "Verilen sayı tablosunun toplamını ve ortalamasını (ondalıklı) yaz.",
   """
   TYPES ty_num TYPE STANDARD TABLE OF i WITH EMPTY KEY.
   DATA(lt_num) = VALUE ty_num( ( 4 ) ( 8 ) ( 15 ) ( 16 ) ( 23 ) ( 42 ) ).
   """,
   "Çıktı:\nToplam: 108\nOrtalama: 18",
   """
   DATA lv_sum TYPE i.
   LOOP AT lt_num INTO DATA(lv_n).
     lv_sum = lv_sum + lv_n.
   ENDLOOP.
   DATA(lv_avg) = CONV decfloat34( lv_sum ) / lines( lt_num ).
   WRITE: / |Toplam: { lv_sum }|,
          / |Ortalama: { lv_avg }|.
   """,
   [("LOOP AT lt_num", @"LOOP\s+AT\s+lt_num"), ("lines( )", @"lines\s*\(\s*lt_num\s*\)")],
   "i / i sonucu i'ye yazılırsa yuvarlanır. Ondalık sonuç için bölmeden önce decfloat34 ya da p tipine çevir."),

  new(15, Easy, "İç tablolar", "En küçük ve en büyük",
   "Tablodaki en küçük ve en büyük sayıyı SORT kullanmadan, tek döngüde bul.",
   """
   TYPES ty_num TYPE STANDARD TABLE OF i WITH EMPTY KEY.
   DATA(lt_num) = VALUE ty_num( ( 17 ) ( 3 ) ( 42 ) ( 8 ) ( -5 ) ( 23 ) ).
   """,
   "Çıktı:\nEn küçük: -5\nEn büyük: 42",
   """
   DATA(lv_min) = lt_num[ 1 ].
   DATA(lv_max) = lt_num[ 1 ].
   LOOP AT lt_num INTO DATA(lv_n).
     IF lv_n < lv_min.
       lv_min = lv_n.
     ENDIF.
     IF lv_n > lv_max.
       lv_max = lv_n.
     ENDIF.
   ENDLOOP.
   WRITE: / |En küçük: { lv_min }|,
          / |En büyük: { lv_max }|.
   """,
   [("SORT kullanılmıyor", @"^(?![\s\S]*\bSORT\b)"), ("Tek LOOP", @"LOOP\s+AT\s+lt_num")],
   "Başlangıç değerini 0 değil tablonun ilk elemanı yap; yoksa hepsi negatif olan bir tabloda en büyük yanlış çıkar."),

  new(16, Easy, "İç tablolar", "Tersten sırala",
   "İsim tablosunu Z'den A'ya sıralayıp her ismi ayrı satıra yaz.",
   """
   TYPES ty_names TYPE STANDARD TABLE OF string WITH EMPTY KEY.
   DATA(lt_names) = VALUE ty_names( ( `Zeynep` ) ( `Ali` ) ( `Mehmet` ) ( `Ayşe` ) ( `Can` ) ).
   """,
   "Çıktı:\nZeynep\nMehmet\nCan\nAyşe\nAli",
   """
   SORT lt_names BY table_line DESCENDING.
   LOOP AT lt_names INTO DATA(lv_name).
     WRITE / lv_name.
   ENDLOOP.
   """,
   [("SORT ... DESCENDING", @"SORT\s+lt_names[\s\S]*DESCENDING"), ("BY table_line", @"BY\s+table_line")],
   "Tablo WITH EMPTY KEY tanımlı: anahtarsız tabloda SORT itab DESCENDING hiçbir şey yapmaz. BY table_line yazmak gerekir."),

  new(17, Easy, "İç tablolar", "Tekrarları sil",
   "Tablodaki tekrar eden sayıları sil; kalanları küçükten büyüğe yaz.",
   """
   TYPES ty_num TYPE STANDARD TABLE OF i WITH EMPTY KEY.
   DATA(lt_num) = VALUE ty_num( ( 5 ) ( 3 ) ( 5 ) ( 1 ) ( 3 ) ( 9 ) ( 1 ) ).
   """,
   "Çıktı:\n1 3 5 9",
   """
   SORT lt_num BY table_line.
   DELETE ADJACENT DUPLICATES FROM lt_num COMPARING table_line.
   LOOP AT lt_num INTO DATA(lv_n).
     WRITE lv_n.
   ENDLOOP.
   """,
   [("SORT", @"\bSORT\b"), ("DELETE ADJACENT DUPLICATES", @"DELETE\s+ADJACENT\s+DUPLICATES")],
   "DELETE ADJACENT DUPLICATES sadece yan yana duran tekrarları siler; önce sıralamak gerekir."),

  new(18, Easy, "SQL", "Havayollarını listele",
   "SCARR tablosundaki havayollarının kodunu ve adını, koda göre sıralı listele. Yeni SQL sözdizimini kullan (@, virgüllü alan listesi).",
   null,
   "Çıktı (örnek):\nAA  American Airlines\nAB  Air Berlin\nAC  Air Canada\n...",
   """
   SELECT carrid, carrname
     FROM scarr
     ORDER BY carrid
     INTO TABLE @DATA(lt_scarr).

   LOOP AT lt_scarr INTO DATA(ls_scarr).
     WRITE: / ls_scarr-carrid, ls_scarr-carrname.
   ENDLOOP.
   """,
   [("SELECT ... FROM scarr", @"SELECT[\s\S]+FROM\s+scarr"), ("ORDER BY carrid", @"ORDER\s+BY\s+carrid"), ("INTO TABLE @DATA(...)", @"INTO\s+TABLE\s+@\s*DATA\s*\(")],
   "Yeni sözdiziminde INTO en sona da yazılabilir; alanlar virgülle ayrılır."),

  // ---------------- ORTA ----------------
  new(19, Medium, "Metin", "Kelime sayısı",
   "Metindeki kelime sayısını bul. Kelimeler arasında birden fazla boşluk olabilir; metin boşsa 0 yaz.",
   "PARAMETERS p_text TYPE c LENGTH 100 LOWER CASE.",
   "Girdi: p_text = '  ABAP   ile    kod yazmak '\nÇıktı:\nKelime: 4",
   """
   DATA(lv_text) = condense( p_text ).
   DATA lv_count TYPE i.
   IF lv_text IS NOT INITIAL.
     SPLIT lv_text AT space INTO TABLE DATA(lt_words).
     lv_count = lines( lt_words ).
   ENDIF.
   WRITE |Kelime: { lv_count }|.
   """,
   [("Fazla boşlukları temizleme", @"condense\s*\(|CONDENSE"), ("SPLIT ... INTO TABLE", @"SPLIT[\s\S]+INTO\s+TABLE"), ("lines( )", @"lines\s*\(")],
   "condense( ) baştaki/sondaki boşlukları siler ve aradaki çoklu boşlukları teke indirir."),

  new(20, Medium, "İç tablolar", "Harf frekansı",
   "Metindeki her harfin kaç kez geçtiğini harf sırasıyla yaz. Boşlukları sayma; büyük/küçük harf fark etmez.",
   "PARAMETERS p_text TYPE c LENGTH 50 LOWER CASE.",
   "Girdi: p_text = 'Ankara'\nÇıktı:\na 3\nk 1\nn 1\nr 1",
   """
   TYPES: BEGIN OF ty_freq,
            letter TYPE c LENGTH 1,
            count  TYPE i,
          END OF ty_freq.
   DATA lt_freq TYPE SORTED TABLE OF ty_freq WITH UNIQUE KEY letter.
   DATA ls_freq TYPE ty_freq.

   DATA(lv_text) = to_lower( p_text ).
   DATA(lv_len) = strlen( lv_text ).
   DO lv_len TIMES.
     DATA(lv_ch) = substring( val = lv_text off = sy-index - 1 len = 1 ).
     CHECK lv_ch <> ` `.
     ls_freq = VALUE #( letter = lv_ch count = 1 ).
     COLLECT ls_freq INTO lt_freq.
   ENDDO.

   LOOP AT lt_freq INTO ls_freq.
     WRITE: / ls_freq-letter, ls_freq-count.
   ENDLOOP.
   """,
   [("Anahtarlı tablo (SORTED / HASHED)", @"SORTED\s+TABLE|HASHED\s+TABLE"), ("Sayma (COLLECT ya da sayaç)", @"COLLECT|count\s*=\s*\S*count\s*\+\s*1|\+\s*1")],
   "COLLECT aynı anahtarlı satır varsa sayısal alanları toplar, yoksa satırı ekler. Sıralı tablo kullanırsan çıktı kendiliğinden harf sırasında olur."),

  new(21, Medium, "Matematik", "Asal mı?",
   "Girilen sayının asal olup olmadığını yaz. Bölenleri sadece karekökü kadar dene.",
   "PARAMETERS p_n TYPE i.",
   "Girdi: p_n = 97 → 97 asal\nGirdi: p_n = 91 → 91 asal değil (7 x 13)\nGirdi: p_n = 1 → 1 asal değil",
   """
   DATA(lv_prime) = xsdbool( p_n >= 2 ).
   DATA lv_d TYPE i VALUE 2.
   WHILE lv_prime = abap_true AND lv_d * lv_d <= p_n.
     IF p_n MOD lv_d = 0.
       lv_prime = abap_false.
     ENDIF.
     lv_d = lv_d + 1.
   ENDWHILE.

   IF lv_prime = abap_true.
     WRITE |{ p_n } asal|.
   ELSE.
     WRITE |{ p_n } asal değil|.
   ENDIF.
   """,
   [("Bölünebilirlik (MOD)", @"MOD"), ("Karekök sınırı", @"\*\s*\w+\s*<=|sqrt\s*\("), ("2'den küçükler", @"<\s*2|>=\s*2|<=\s*1")],
   "d * d <= n koşulu karekök sınırıdır. 0, 1 ve negatif sayılar asal değildir."),

  new(22, Medium, "Matematik", "1–100 arası asallar",
   "1 ile 100 arasındaki bütün asal sayıları yan yana yaz (25 tane olmalı).",
   null,
   "Çıktı:\n2 3 5 7 11 13 17 19 23 29 31 37 41 43 47 53 59 61 67 71 73 79 83 89 97",
   """
   DO 99 TIMES.
     DATA(lv_n) = sy-index + 1.
     DATA(lv_is_prime) = abap_true.
     DATA(lv_d) = 2.
     WHILE lv_d * lv_d <= lv_n.
       IF lv_n MOD lv_d = 0.
         lv_is_prime = abap_false.
         EXIT.
       ENDIF.
       lv_d = lv_d + 1.
     ENDWHILE.
     IF lv_is_prime = abap_true.
       WRITE lv_n.
     ENDIF.
   ENDDO.
   """,
   [("İç içe döngü", @"(DO|WHILE|LOOP)[\s\S]+(DO|WHILE)[\s\S]+(ENDDO|ENDWHILE)[\s\S]+(ENDDO|ENDWHILE)"), ("MOD", @"MOD")],
   "İç döngüdeki EXIT sadece iç döngüden çıkar. Her sayı için bayrağı (lv_is_prime) yeniden abap_true yapmayı unutma."),

  new(23, Medium, "Matematik", "Fibonacci",
   "Fibonacci dizisinin ilk N terimini yaz (0 ve 1 ile başlar).",
   "PARAMETERS p_n TYPE i.",
   "Girdi: p_n = 10\nÇıktı:\n0 1 1 2 3 5 8 13 21 34",
   """
   DATA: lv_a TYPE int8 VALUE 0,
         lv_b TYPE int8 VALUE 1.
   DO p_n TIMES.
     WRITE lv_a.
     DATA(lv_next) = lv_a + lv_b.
     lv_a = lv_b.
     lv_b = lv_next.
   ENDDO.
   """,
   [("İki önceki terimin toplamı", @"=\s*\w+\s*\+\s*\w+"), ("Döngü", @"\bDO\b|\bWHILE\b")],
   "Her adımda sadece son iki terimi tutman yeter; bütün diziyi saklamana gerek yok."),

  new(24, Medium, "Matematik", "EBOB ve EKOK",
   "İki pozitif sayının en büyük ortak bölenini (Öklid algoritmasıyla) ve en küçük ortak katını bul.",
   """
   PARAMETERS: p_a TYPE i,
               p_b TYPE i.
   """,
   "Girdi: p_a = 12, p_b = 18\nÇıktı:\nEBOB: 6\nEKOK: 36",
   """
   DATA(lv_a) = p_a.
   DATA(lv_b) = p_b.
   WHILE lv_b <> 0.
     DATA(lv_r) = lv_a MOD lv_b.
     lv_a = lv_b.
     lv_b = lv_r.
   ENDWHILE.
   DATA(lv_lcm) = p_a DIV lv_a * p_b.
   WRITE: / |EBOB: { lv_a }|,
          / |EKOK: { lv_lcm }|.
   """,
   [("WHILE ... <> 0", @"WHILE[\s\S]*<>\s*0"), ("Kalan (MOD)", @"MOD"), ("EKOK = a / ebob * b", @"(DIV|/)[\s\S]*\*|\*[\s\S]*(DIV|/)")],
   "Öklid: (a, b) → (b, a MOD b), b sıfır olana kadar. EKOK = a / EBOB * b (önce bölmek taşmayı önler)."),

  new(25, Medium, "Matematik", "Basamak toplamı",
   "Bir tam sayının basamaklarının toplamını metne çevirmeden, sadece DIV ve MOD ile bul. Negatif sayılar da çalışsın.",
   "PARAMETERS p_n TYPE i.",
   "Girdi: p_n = 9875\nÇıktı:\nBasamak toplamı: 29",
   """
   DATA(lv_n) = abs( p_n ).
   DATA lv_sum TYPE i.
   WHILE lv_n > 0.
     lv_sum = lv_sum + lv_n MOD 10.
     lv_n = lv_n DIV 10.
   ENDWHILE.
   WRITE |Basamak toplamı: { lv_sum }|.
   """,
   [("MOD 10", @"MOD\s+10"), ("DIV 10", @"DIV\s+10"), ("Mutlak değer", @"abs\s*\(|<\s*0")],
   "n MOD 10 son basamağı verir, n DIV 10 son basamağı atar."),

  new(26, Medium, "Matematik", "Armstrong sayıları",
   "100 ile 999 arasında, basamaklarının küplerinin toplamı kendisine eşit olan sayıları yaz (ör. 153 = 1³ + 5³ + 3³).",
   null,
   "Çıktı:\n153\n370\n371\n407",
   """
   DO 900 TIMES.
     DATA(lv_n) = sy-index + 99.
     DATA(lv_h) = lv_n DIV 100.
     DATA(lv_t) = lv_n DIV 10 MOD 10.
     DATA(lv_o) = lv_n MOD 10.
     IF lv_h * lv_h * lv_h + lv_t * lv_t * lv_t + lv_o * lv_o * lv_o = lv_n.
       WRITE / lv_n.
     ENDIF.
   ENDDO.
   """,
   [("Basamakları ayırma", @"DIV\s+100|DIV\s+10"), ("Küp", @"\*\*\s*3|(\w+)\s*\*\s*\1\s*\*\s*\1")],
   "Yüzler: n DIV 100, onlar: n DIV 10 MOD 10, birler: n MOD 10."),

  new(27, Medium, "İç tablolar", "İkinci en büyük",
   "Tablodaki ikinci en büyük farklı sayıyı bul. Yoksa 'Yok' yaz.",
   """
   TYPES ty_num TYPE STANDARD TABLE OF i WITH EMPTY KEY.
   DATA(lt_num) = VALUE ty_num( ( 12 ) ( 45 ) ( 7 ) ( 45 ) ( 33 ) ( 12 ) ).
   """,
   "Çıktı:\nİkinci en büyük: 33",
   """
   SORT lt_num BY table_line DESCENDING.
   DELETE ADJACENT DUPLICATES FROM lt_num COMPARING table_line.
   IF lines( lt_num ) >= 2.
     WRITE |İkinci en büyük: { lt_num[ 2 ] }|.
   ELSE.
     WRITE 'Yok'.
   ENDIF.

   " Tek geçişte (sıralamadan) çözüm de olur: en büyük ve ikinci en büyüğü iki değişkende tut.
   """,
   [("Tekrarlar (45 iki kez) ele alınıyor", @"DUPLICATES|<>|>\s*\w+[\s\S]*<\s*\w+"), ("Yok durumu", @"Yok")],
   "45 iki kez var: 'ikinci eleman' 45 değil, 33 olmalı."),

  new(28, Medium, "Metin", "Anagram",
   "İki kelime aynı harflerden oluşuyorsa (sıra farklı olabilir) 'Anagram', değilse 'Anagram değil' yaz. Büyük/küçük harf ve boşluk önemsiz.",
   """
   PARAMETERS: p_word1 TYPE c LENGTH 30 LOWER CASE,
               p_word2 TYPE c LENGTH 30 LOWER CASE.
   """,
   "Girdi: p_word1 = 'Listen', p_word2 = 'Silent'\nÇıktı:\nAnagram",
   """
   TYPES ty_chars TYPE STANDARD TABLE OF string WITH EMPTY KEY.
   DATA(lv_a) = to_lower( replace( val = p_word1 sub = ` ` with = `` occ = 0 ) ).
   DATA(lv_b) = to_lower( replace( val = p_word2 sub = ` ` with = `` occ = 0 ) ).

   DATA(lt_a) = VALUE ty_chars( FOR k = 0 UNTIL k >= strlen( lv_a ) ( substring( val = lv_a off = k len = 1 ) ) ).
   DATA(lt_b) = VALUE ty_chars( FOR k = 0 UNTIL k >= strlen( lv_b ) ( substring( val = lv_b off = k len = 1 ) ) ).
   SORT lt_a BY table_line.
   SORT lt_b BY table_line.

   IF lt_a = lt_b.
     WRITE 'Anagram'.
   ELSE.
     WRITE 'Anagram değil'.
   ENDIF.
   """,
   [("Harfleri tabloya ayırma", @"FOR\s+\w+\s*=|DO\b|SPLIT"), ("Sıralama", @"\bSORT\b"), ("Karşılaştırma", @"IF\s+\w+\s*=\s*\w+")],
   "Harfleri sıralanmış iki kelime eşitse anagramdır. İç tablolar = ile doğrudan karşılaştırılabilir."),

  new(29, Medium, "Algoritmalar", "Kabarcık sıralaması",
   "Tabloyu SORT komutu kullanmadan, kabarcık sıralaması (bubble sort) ile küçükten büyüğe sırala.",
   """
   TYPES ty_num TYPE STANDARD TABLE OF i WITH EMPTY KEY.
   DATA(lt_num) = VALUE ty_num( ( 29 ) ( 10 ) ( 14 ) ( 37 ) ( 13 ) ).
   """,
   "Çıktı:\n10 13 14 29 37",
   """
   DATA(lv_pass) = lines( lt_num ) - 1.
   DO lv_pass TIMES.
     DO lv_pass TIMES.
       DATA(lv_i) = sy-index.
       IF lt_num[ lv_i ] > lt_num[ lv_i + 1 ].
         DATA(lv_tmp) = lt_num[ lv_i ].
         lt_num[ lv_i ] = lt_num[ lv_i + 1 ].
         lt_num[ lv_i + 1 ] = lv_tmp.
       ENDIF.
     ENDDO.
   ENDDO.

   LOOP AT lt_num INTO DATA(lv_n).
     WRITE lv_n.
   ENDLOOP.
   """,
   [("SORT kullanılmıyor", @"^(?![\s\S]*\bSORT\b)"), ("Yer değiştirme (geçici değişken)", @"tmp|temp|gecici|swap")],
   "Her turda yan yana iki elemanı karşılaştır, büyük olanı sağa taşı. Tablo ifadesine yazılabilir: lt_num[ i ] = ..."),

  new(30, Medium, "Algoritmalar", "İkili arama",
   "Sıralı tabloda aranan sayıyı READ TABLE ... BINARY SEARCH kullanmadan, kendi ikili aramanla bul; bulursan sırasını, bulamazsan 'Bulunamadı' yaz.",
   """
   TYPES ty_num TYPE STANDARD TABLE OF i WITH EMPTY KEY.
   DATA(lt_num) = VALUE ty_num( ( 3 ) ( 8 ) ( 15 ) ( 21 ) ( 34 ) ( 42 ) ( 57 ) ( 68 ) ( 79 ) ( 91 ) ).
   PARAMETERS p_x TYPE i.
   """,
   "Girdi: p_x = 57 → 7. sırada\nGirdi: p_x = 50 → Bulunamadı",
   """
   DATA(lv_low) = 1.
   DATA(lv_high) = lines( lt_num ).
   DATA lv_found TYPE i.
   WHILE lv_low <= lv_high.
     DATA(lv_mid) = ( lv_low + lv_high ) DIV 2.
     IF lt_num[ lv_mid ] = p_x.
       lv_found = lv_mid.
       EXIT.
     ELSEIF lt_num[ lv_mid ] < p_x.
       lv_low = lv_mid + 1.
     ELSE.
       lv_high = lv_mid - 1.
     ENDIF.
   ENDWHILE.

   IF lv_found > 0.
     WRITE |{ lv_found }. sırada|.
   ELSE.
     WRITE 'Bulunamadı'.
   ENDIF.
   """,
   [("Orta nokta", @"DIV\s+2|/\s*2"), ("Alt/üst sınır güncelleme", @"\+\s*1[\s\S]*-\s*1|-\s*1[\s\S]*\+\s*1"), ("BINARY SEARCH kullanılmıyor", @"^(?![\s\S]*BINARY\s+SEARCH)")],
   "Her adımda aralığın ortasına bak; aranan daha büyükse sağ yarıda, küçükse sol yarıda devam et."),

  new(31, Medium, "SQL", "Havayolu başına doluluk",
   "SFLIGHT'tan her havayolu için toplam dolu koltuk (seatsocc) ve toplam kapasiteyi (seatsmax) veritabanında toplayarak oku ve yaz.",
   null,
   "Çıktı (örnek):\nAA   9.852   11.880\nLH  14.230   17.640\n...",
   """
   SELECT carrid,
          SUM( seatsocc ) AS occupied,
          SUM( seatsmax ) AS capacity
     FROM sflight
     GROUP BY carrid
     ORDER BY carrid
     INTO TABLE @DATA(lt_total).

   LOOP AT lt_total INTO DATA(ls_total).
     WRITE: / ls_total-carrid, ls_total-occupied, ls_total-capacity.
   ENDLOOP.
   """,
   [("SUM( )", @"SUM\s*\("), ("GROUP BY carrid", @"GROUP\s+BY\s+carrid"), ("FROM sflight", @"FROM\s+sflight")],
   "Toplamayı ABAP'ta döngüyle değil, veritabanında SUM + GROUP BY ile yap: daha az veri taşınır."),

  new(32, Medium, "İç tablolar", "Bölge toplamları (GROUP BY döngüsü)",
   "Satış tablosunu bölgeye göre grupla ve her bölgenin toplam tutarını yaz. LOOP AT ... GROUP BY kullan.",
   """
   TYPES: BEGIN OF ty_sale,
            region TYPE string,
            amount TYPE p LENGTH 15 DECIMALS 2,
          END OF ty_sale,
          ty_sales TYPE STANDARD TABLE OF ty_sale WITH EMPTY KEY.
   DATA(lt_sales) = VALUE ty_sales( ( region = `Ege`      amount = '1500.00' )
                                    ( region = `Marmara`  amount = '2400.50' )
                                    ( region = `Ege`      amount = '750.25' )
                                    ( region = `Akdeniz`  amount = '980.00' )
                                    ( region = `Marmara`  amount = '100.00' ) ).
   """,
   "Çıktı:\nEge       2250.25\nMarmara   2500.50\nAkdeniz    980.00",
   """
   DATA lv_total TYPE p LENGTH 15 DECIMALS 2.
   LOOP AT lt_sales INTO DATA(ls_sale)
        GROUP BY ls_sale-region
        ASSIGNING FIELD-SYMBOL(<lv_region>).
     CLEAR lv_total.
     LOOP AT GROUP <lv_region> INTO DATA(ls_member).
       lv_total = lv_total + ls_member-amount.
     ENDLOOP.
     WRITE: / <lv_region>, lv_total.
   ENDLOOP.
   """,
   [("GROUP BY", @"GROUP\s+BY"), ("LOOP AT GROUP", @"LOOP\s+AT\s+GROUP"), ("Toplamı sıfırlama", @"CLEAR|=\s*0\s*\.|REDUCE")],
   "Tek alana göre gruplayınca grup değişkeni doğrudan o alanın değeridir. Her grupta toplamı sıfırlamayı unutma."),

  new(33, Medium, "SQL", "Uçuş rotaları (JOIN)",
   "SPFLI ile SCARR'ı INNER JOIN ile birleştir; havayolu adı, uçuş numarası, kalkış ve varış şehrini havayolu adına göre sıralı yaz.",
   null,
   "Çıktı (örnek):\nAmerican Airlines  0017  NEW YORK   SAN FRANCISCO\nLufthansa          0400  FRANKFURT  NEW YORK",
   """
   SELECT c~carrname, p~connid, p~cityfrom, p~cityto
     FROM spfli AS p
     INNER JOIN scarr AS c ON c~carrid = p~carrid
     ORDER BY c~carrname, p~connid
     INTO TABLE @DATA(lt_routes).

   LOOP AT lt_routes INTO DATA(ls_route).
     WRITE: / ls_route-carrname, ls_route-connid, ls_route-cityfrom, ls_route-cityto.
   ENDLOOP.
   """,
   [("INNER JOIN", @"INNER\s+JOIN"), ("ON ... carrid = ... carrid", @"ON\s+\w+~carrid\s*=\s*\w+~carrid"), ("Takma ad ve ~", @"~")],
   "JOIN'de alanlar tablo~alan biçiminde yazılır. İki ayrı SELECT + LOOP içinde READ TABLE yerine tek sorgu daha verimlidir."),

  new(34, Medium, "Nesne yönelimli", "Dikdörtgen sınıfı",
   "Yerel bir lcl_rectangle sınıfı yaz: constructor genişlik ve yüksekliği alsın, area( ) alanı, perimeter( ) çevreyi döndürsün. Alanlar private olsun. Sonra 3 x 4 bir dikdörtgen oluşturup sonuçları yaz.",
   null,
   "Çıktı:\nAlan: 12\nÇevre: 14",
   """
   CLASS lcl_rectangle DEFINITION.
     PUBLIC SECTION.
       METHODS constructor IMPORTING iv_width  TYPE decfloat34
                                     iv_height TYPE decfloat34.
       METHODS area      RETURNING VALUE(rv_area)      TYPE decfloat34.
       METHODS perimeter RETURNING VALUE(rv_perimeter) TYPE decfloat34.
     PRIVATE SECTION.
       DATA: mv_width  TYPE decfloat34,
             mv_height TYPE decfloat34.
   ENDCLASS.

   CLASS lcl_rectangle IMPLEMENTATION.
     METHOD constructor.
       mv_width  = iv_width.
       mv_height = iv_height.
     ENDMETHOD.
     METHOD area.
       rv_area = mv_width * mv_height.
     ENDMETHOD.
     METHOD perimeter.
       rv_perimeter = 2 * ( mv_width + mv_height ).
     ENDMETHOD.
   ENDCLASS.

   START-OF-SELECTION.
     DATA(lo_rect) = NEW lcl_rectangle( iv_width = 3 iv_height = 4 ).
     WRITE: / |Alan: { lo_rect->area( ) }|,
            / |Çevre: { lo_rect->perimeter( ) }|.
   """,
   [("CLASS ... DEFINITION / IMPLEMENTATION", @"CLASS\s+lcl_rectangle\s+DEFINITION[\s\S]*CLASS\s+lcl_rectangle\s+IMPLEMENTATION"), ("constructor", @"METHODS\s+constructor"), ("PRIVATE SECTION", @"PRIVATE\s+SECTION"), ("RETURNING VALUE(...)", @"RETURNING\s+VALUE\s*\(")],
   "Fonksiyonel metot (RETURNING) string şablonu içinde doğrudan çağrılabilir: { lo_rect->area( ) }."),

  new(35, Medium, "Nesne yönelimli", "Şekiller (kalıtım)",
   "Soyut lcl_shape sınıfı yaz (soyut name( ) ve area( ) metotları). lcl_circle (yarıçap) ve lcl_square (kenar) bundan türesin ve metotları yeniden tanımlasın. İki şekli aynı tabloya koyup döngüde adlarını ve alanlarını yaz.",
   null,
   "Çıktı:\nDaire: 12.56636\nKare: 9",
   """
   CLASS lcl_shape DEFINITION ABSTRACT.
     PUBLIC SECTION.
       METHODS name ABSTRACT RETURNING VALUE(rv_name) TYPE string.
       METHODS area ABSTRACT RETURNING VALUE(rv_area) TYPE decfloat34.
   ENDCLASS.

   CLASS lcl_circle DEFINITION INHERITING FROM lcl_shape.
     PUBLIC SECTION.
       METHODS constructor IMPORTING iv_radius TYPE decfloat34.
       METHODS name REDEFINITION.
       METHODS area REDEFINITION.
     PRIVATE SECTION.
       DATA mv_radius TYPE decfloat34.
   ENDCLASS.

   CLASS lcl_circle IMPLEMENTATION.
     METHOD constructor.
       super->constructor( ).
       mv_radius = iv_radius.
     ENDMETHOD.
     METHOD name.
       rv_name = `Daire`.
     ENDMETHOD.
     METHOD area.
       rv_area = '3.14159' * mv_radius * mv_radius.
     ENDMETHOD.
   ENDCLASS.

   CLASS lcl_square DEFINITION INHERITING FROM lcl_shape.
     PUBLIC SECTION.
       METHODS constructor IMPORTING iv_side TYPE decfloat34.
       METHODS name REDEFINITION.
       METHODS area REDEFINITION.
     PRIVATE SECTION.
       DATA mv_side TYPE decfloat34.
   ENDCLASS.

   CLASS lcl_square IMPLEMENTATION.
     METHOD constructor.
       super->constructor( ).
       mv_side = iv_side.
     ENDMETHOD.
     METHOD name.
       rv_name = `Kare`.
     ENDMETHOD.
     METHOD area.
       rv_area = mv_side * mv_side.
     ENDMETHOD.
   ENDCLASS.

   START-OF-SELECTION.
     DATA lt_shapes TYPE STANDARD TABLE OF REF TO lcl_shape WITH EMPTY KEY.
     lt_shapes = VALUE #( ( NEW lcl_circle( 2 ) ) ( NEW lcl_square( 3 ) ) ).
     LOOP AT lt_shapes INTO DATA(lo_shape).
       WRITE / |{ lo_shape->name( ) }: { lo_shape->area( ) }|.
     ENDLOOP.
   """,
   [("ABSTRACT sınıf", @"DEFINITION\s+ABSTRACT"), ("INHERITING FROM lcl_shape", @"INHERITING\s+FROM\s+lcl_shape"), ("REDEFINITION", @"REDEFINITION"), ("super->constructor( )", @"super->constructor")],
   "Alt sınıfın constructor'ı önce super->constructor( ) çağırmalı. Tablo REF TO lcl_shape tipinde olunca her satırda doğru alt sınıfın metodu çalışır (çok biçimlilik)."),

  new(36, Medium, "Nesne yönelimli", "Kendi istisna sınıfın",
   "cx_static_check'ten türeyen lcx_negative istisna sınıfı yaz. lcl_math=>safe_sqrt( ) statik metodu negatif sayıda bu istisnayı fırlatsın, değilse karekökü döndürsün. -4 ve 16 ile çağırıp TRY/CATCH ile sonucu yaz.",
   null,
   "Çıktı:\nNegatif sayının karekökü alınamaz\n√16 = 4",
   """
   CLASS lcx_negative DEFINITION INHERITING FROM cx_static_check.
   ENDCLASS.
   CLASS lcx_negative IMPLEMENTATION.
   ENDCLASS.

   CLASS lcl_math DEFINITION.
     PUBLIC SECTION.
       CLASS-METHODS safe_sqrt IMPORTING iv_x        TYPE decfloat34
                               RETURNING VALUE(rv_x) TYPE decfloat34
                               RAISING   lcx_negative.
   ENDCLASS.

   CLASS lcl_math IMPLEMENTATION.
     METHOD safe_sqrt.
       IF iv_x < 0.
         RAISE EXCEPTION TYPE lcx_negative.
       ENDIF.
       rv_x = sqrt( iv_x ).
     ENDMETHOD.
   ENDCLASS.

   START-OF-SELECTION.
     DATA lt_inputs TYPE STANDARD TABLE OF decfloat34 WITH EMPTY KEY.
     lt_inputs = VALUE #( ( -4 ) ( 16 ) ).
     LOOP AT lt_inputs INTO DATA(lv_x).
       TRY.
           WRITE / |√{ lv_x } = { lcl_math=>safe_sqrt( lv_x ) }|.
         CATCH lcx_negative.
           WRITE / 'Negatif sayının karekökü alınamaz'.
       ENDTRY.
     ENDLOOP.
   """,
   [("INHERITING FROM cx_static_check", @"INHERITING\s+FROM\s+cx_static_check"), ("RAISING lcx_negative", @"RAISING\s+lcx_negative"), ("RAISE EXCEPTION TYPE", @"RAISE\s+EXCEPTION\s+TYPE"), ("TRY / CATCH", @"TRY\.[\s\S]*CATCH\s+lcx_negative")],
   "cx_static_check'ten türeyen istisnalar metot imzasında RAISING ile bildirilmek zorundadır; bildirilmezse sözdizimi uyarısı alırsın."),

  // ---------------- ZOR ----------------
  new(37, Hard, "Algoritmalar", "Parantez dengesi",
   "Metindeki ( ) [ ] { } parantezlerinin doğru açılıp kapandığını kontrol et. Yığın (stack) olarak bir iç tablo kullan. Diğer karakterleri yok say.",
   "PARAMETERS p_text TYPE c LENGTH 60 LOWER CASE.",
   "Girdi: '{ a[ 1 ]-b ( c ) }' → Dengeli\nGirdi: '( [ ) ]' → Dengesiz\nGirdi: '(()' → Dengesiz",
   """
   DATA lt_stack TYPE STANDARD TABLE OF string WITH EMPTY KEY.
   DATA(lv_ok) = abap_true.
   DATA(lv_len) = strlen( p_text ).

   DO lv_len TIMES.
     DATA(lv_ch) = substring( val = p_text off = sy-index - 1 len = 1 ).
     CASE lv_ch.
       WHEN `(` OR `[` OR `{`.
         APPEND lv_ch TO lt_stack.
       WHEN `)` OR `]` OR `}`.
         DATA(lv_open) = SWITCH string( lv_ch WHEN `)` THEN `(` WHEN `]` THEN `[` ELSE `{` ).
         DATA(lv_top) = lines( lt_stack ).
         IF lv_top = 0.
           lv_ok = abap_false.
           EXIT.
         ENDIF.
         IF lt_stack[ lv_top ] <> lv_open.
           lv_ok = abap_false.
           EXIT.
         ENDIF.
         DELETE lt_stack INDEX lv_top.
     ENDCASE.
   ENDDO.

   IF lv_ok = abap_true AND lt_stack IS INITIAL.
     WRITE 'Dengeli'.
   ELSE.
     WRITE 'Dengesiz'.
   ENDIF.
   """,
   [("Yığına ekleme (APPEND / INSERT)", @"APPEND|INSERT"), ("Yığından çıkarma (DELETE ... INDEX)", @"DELETE\s+\w+\s+INDEX"), ("Sonda yığın boş mu?", @"IS\s+INITIAL|lines\s*\([^)]*\)\s*=\s*0")],
   "Açılan parantezi yığına at; kapanan gelince yığının tepesi eşi mi diye bak. Sonda yığında parantez kaldıysa da dengesizdir."),

  new(38, Hard, "Algoritmalar", "Sayıdan Roma rakamına",
   "1–3999 arasındaki sayıyı Roma rakamına çevir. Değer–sembol eşlemesini (900 = CM, 4 = IV gibi çiftler dahil) bir iç tabloda tut.",
   "PARAMETERS p_n TYPE i.",
   "Girdi: p_n = 1994\nÇıktı:\nMCMXCIV\n\nGirdi: p_n = 2026\nÇıktı:\nMMXXVI",
   """
   TYPES: BEGIN OF ty_roman,
            value  TYPE i,
            symbol TYPE string,
          END OF ty_roman,
          ty_romans TYPE STANDARD TABLE OF ty_roman WITH EMPTY KEY.

   DATA(lt_map) = VALUE ty_romans( ( value = 1000 symbol = `M` )  ( value = 900 symbol = `CM` )
                                   ( value = 500  symbol = `D` )  ( value = 400 symbol = `CD` )
                                   ( value = 100  symbol = `C` )  ( value = 90  symbol = `XC` )
                                   ( value = 50   symbol = `L` )  ( value = 40  symbol = `XL` )
                                   ( value = 10   symbol = `X` )  ( value = 9   symbol = `IX` )
                                   ( value = 5    symbol = `V` )  ( value = 4   symbol = `IV` )
                                   ( value = 1    symbol = `I` ) ).
   DATA(lv_n) = p_n.
   DATA lv_roman TYPE string.
   LOOP AT lt_map INTO DATA(ls_map).
     WHILE lv_n >= ls_map-value.
       lv_roman = lv_roman && ls_map-symbol.
       lv_n = lv_n - ls_map-value.
     ENDWHILE.
   ENDLOOP.
   WRITE lv_roman.
   """,
   [("Eşleme tablosu", @"VALUE\s+[\w#]+\s*\(|APPEND"), ("CM / IV gibi çiftler", @"CM[\s\S]*IV|IV[\s\S]*CM"), ("Büyükten küçüğe çıkarma", @"-\s*\w+-value|-\s*\w+")],
   "Büyükten küçüğe giderek sayıdan çıkarabildiğin kadar sembolü ekle."),

  new(39, Hard, "Algoritmalar", "Roma rakamından sayıya",
   "Roma rakamını sayıya çevir. Kural: bir sembol sağındakinden küçükse çıkarılır (IV = 4), değilse eklenir.",
   "PARAMETERS p_roman TYPE c LENGTH 15.",
   "Girdi: p_roman = 'MCMXCIV'\nÇıktı:\n1994",
   """
   TYPES: BEGIN OF ty_val,
            symbol TYPE c LENGTH 1,
            value  TYPE i,
          END OF ty_val.
   DATA lt_val TYPE HASHED TABLE OF ty_val WITH UNIQUE KEY symbol.
   lt_val = VALUE #( ( symbol = 'I' value = 1 )   ( symbol = 'V' value = 5 )
                     ( symbol = 'X' value = 10 )  ( symbol = 'L' value = 50 )
                     ( symbol = 'C' value = 100 ) ( symbol = 'D' value = 500 )
                     ( symbol = 'M' value = 1000 ) ).

   DATA(lv_s) = to_upper( condense( p_roman ) ).
   DATA(lv_len) = strlen( lv_s ).
   DATA lv_total TYPE i.
   DO lv_len TIMES.
     DATA(lv_i) = sy-index - 1.
     DATA(lv_cur) = lt_val[ symbol = substring( val = lv_s off = lv_i len = 1 ) ]-value.
     DATA(lv_next) = COND i( WHEN lv_i + 1 < lv_len
                             THEN lt_val[ symbol = substring( val = lv_s off = lv_i + 1 len = 1 ) ]-value ).
     lv_total = COND #( WHEN lv_cur < lv_next THEN lv_total - lv_cur
                                              ELSE lv_total + lv_cur ).
   ENDDO.
   WRITE lv_total.
   """,
   [("Sembol → değer eşlemesi", @"HASHED|SORTED|CASE|SWITCH"), ("Sağdaki ile karşılaştırma", @"<\s*\w*next|next\w*\s*>|\+\s*1"), ("Çıkarma kuralı", @"-\s*\w*cur|-\s*\w+")],
   "Hash tablo ile sembolün değerine sabit sürede ulaşılır. Son sembolün sağında bir şey yoktur; COND ELSE'siz 0 döner."),

  new(40, Hard, "Metin", "Sezar şifresi",
   "Metindeki A–Z harflerini K adım kaydır (Z'den sonra A'ya döner), diğer karakterleri olduğu gibi bırak. Çıktı büyük harf olsun. K negatifse geri kaydırsın.",
   """
   PARAMETERS: p_text TYPE c LENGTH 50 LOWER CASE,
               p_k    TYPE i.
   """,
   "Girdi: p_text = 'Merhaba Dunya', p_k = 3\nÇıktı:\nPHUKDED GXQBD",
   """
   CONSTANTS lc_abc TYPE string VALUE `ABCDEFGHIJKLMNOPQRSTUVWXYZ`.
   DATA lv_out TYPE string.
   DATA(lv_in) = to_upper( p_text ).
   DATA(lv_len) = strlen( lv_in ).

   DO lv_len TIMES.
     DATA(lv_ch) = substring( val = lv_in off = sy-index - 1 len = 1 ).
     FIND lv_ch IN lc_abc MATCH OFFSET DATA(lv_pos).
     IF sy-subrc = 0.
       lv_out = lv_out && substring( val = lc_abc off = ( lv_pos + p_k ) MOD 26 len = 1 ).
     ELSE.
       lv_out = lv_out && lv_ch.
     ENDIF.
   ENDDO.
   WRITE lv_out.
   """,
   [("MOD 26 ile başa dönme", @"MOD\s+26"), ("Harf olmayanlar korunuyor", @"ELSE"), ("Alfabedeki yeri (FIND / find( ))", @"FIND|find\s*\(|CA\b")],
   "ABAP'ta MOD sonucu negatif olmaz: (2 - 3) MOD 26 = 25. Bu yüzden geri kaydırma da kendiliğinden çalışır."),

  new(41, Hard, "Metin", "Tekrar sıkıştırma (RLE)",
   "Art arda tekrarlanan karakterleri karakter + adet olarak yaz.",
   "PARAMETERS p_text TYPE c LENGTH 60 LOWER CASE.",
   "Girdi: p_text = 'aaabccdddd'\nÇıktı:\na3b1c2d4",
   """
   DATA: lv_out   TYPE string,
         lv_count TYPE i.
   DATA(lv_len) = strlen( p_text ).

   DO lv_len TIMES.
     DATA(lv_i) = sy-index - 1.
     DATA(lv_ch) = substring( val = p_text off = lv_i len = 1 ).
     DATA(lv_next) = COND string( WHEN lv_i + 1 < lv_len
                                  THEN substring( val = p_text off = lv_i + 1 len = 1 ) ).
     lv_count = lv_count + 1.
     IF lv_next <> lv_ch.
       lv_out = |{ lv_out }{ lv_ch }{ lv_count }|.
       CLEAR lv_count.
     ENDIF.
   ENDDO.
   WRITE lv_out.
   """,
   [("Sayaç", @"\+\s*1"), ("Sonraki karakterle karşılaştırma", @"<>|NE\b"), ("Sayacı sıfırlama", @"CLEAR|=\s*0\s*\.|=\s*1\s*\.")],
   "Son karakterde 'sonraki' yoktur; metnin dışına okumamak için önce sınırı kontrol et (COND ELSE'siz boş döner)."),

  new(42, Hard, "İç tablolar", "İki sayının toplamı (hash tablo)",
   "Tabloda toplamı hedefe eşit olan iki sayının sıralarını bul. İç içe döngü kullanma: gördüğün sayıları bir hash tabloda tut (tek geçiş).",
   """
   TYPES ty_num TYPE STANDARD TABLE OF i WITH EMPTY KEY.
   DATA(lt_num) = VALUE ty_num( ( 2 ) ( 7 ) ( 11 ) ( 15 ) ).
   PARAMETERS p_target TYPE i.
   """,
   "Girdi: p_target = 9\nÇıktı:\n1 ve 2\n\nGirdi: p_target = 26\nÇıktı:\n3 ve 4",
   """
   TYPES: BEGIN OF ty_seen,
            value TYPE i,
            index TYPE i,
          END OF ty_seen.
   DATA lt_seen TYPE HASHED TABLE OF ty_seen WITH UNIQUE KEY value.
   DATA lv_found TYPE abap_bool.

   LOOP AT lt_num INTO DATA(lv_n).
     DATA(lv_idx) = sy-tabix.
     DATA(lv_need) = p_target - lv_n.
     IF line_exists( lt_seen[ value = lv_need ] ).
       WRITE |{ lt_seen[ value = lv_need ]-index } ve { lv_idx }|.
       lv_found = abap_true.
       EXIT.
     ENDIF.
     INSERT VALUE #( value = lv_n index = lv_idx ) INTO TABLE lt_seen.
   ENDLOOP.

   IF lv_found = abap_false.
     WRITE 'Bulunamadı'.
   ENDIF.
   """,
   [("HASHED TABLE", @"HASHED\s+TABLE"), ("Gereken sayı = hedef - sayı", @"p_target\s*-"), ("Tek döngü", @"^(?![\s\S]*LOOP[\s\S]*LOOP[\s\S]*ENDLOOP[\s\S]*ENDLOOP)")],
   "Her sayı için 'hedef - sayı' daha önce görüldü mü diye hash tabloda bak: O(n). İç içe döngü O(n²) olur."),

  new(43, Hard, "İç tablolar", "Matris transpozu",
   "Tablo-içinde-tablo olarak tutulan matrisin transpozunu (satırları sütun yap) al ve satır satır yaz. VALUE + FOR ile tek ifadede oluşturmayı dene.",
   """
   TYPES: ty_row    TYPE STANDARD TABLE OF i WITH EMPTY KEY,
          ty_matrix TYPE STANDARD TABLE OF ty_row WITH EMPTY KEY.
   DATA(lt_m) = VALUE ty_matrix( ( VALUE #( ( 1 ) ( 2 ) ( 3 ) ) )
                                 ( VALUE #( ( 4 ) ( 5 ) ( 6 ) ) ) ).
   """,
   "Çıktı:\n1 4\n2 5\n3 6",
   """
   DATA(lv_rows) = lines( lt_m ).
   DATA(lv_cols) = lines( lt_m[ 1 ] ).

   DATA(lt_t) = VALUE ty_matrix(
     FOR col = 1 UNTIL col > lv_cols
     ( VALUE ty_row( FOR row = 1 UNTIL row > lv_rows ( lt_m[ row ][ col ] ) ) ) ).

   LOOP AT lt_t INTO DATA(lt_line).
     NEW-LINE.
     LOOP AT lt_line INTO DATA(lv_v).
       WRITE lv_v.
     ENDLOOP.
   ENDLOOP.
   """,
   [("Satır ve sütun sayısı", @"lines\s*\("), ("Zincirli erişim [ r ][ c ] ya da iç içe döngü", @"\]\s*\[|LOOP[\s\S]*LOOP|DO[\s\S]*DO"), ("Satır satır yazma", @"NEW-LINE|WRITE\s*/|SKIP")],
   "Transpozda yeni satır sayısı eski sütun sayısıdır: t[ c ][ r ] = m[ r ][ c ]."),

  new(44, Hard, "Algoritmalar", "Pascal üçgeni",
   "Pascal üçgeninin ilk N satırını yaz. Her satırın kenarları 1, içteki her eleman üstündeki iki elemanın toplamıdır.",
   "PARAMETERS p_n TYPE i.",
   "Girdi: p_n = 5\nÇıktı:\n1\n1 1\n1 2 1\n1 3 3 1\n1 4 6 4 1",
   """
   TYPES ty_row TYPE STANDARD TABLE OF i WITH EMPTY KEY.
   DATA lt_row TYPE ty_row.

   DO p_n TIMES.
     DATA(lt_prev) = lt_row.
     CLEAR lt_row.
     DATA(lv_size) = sy-index.
     DO lv_size TIMES.
       DATA(lv_k) = sy-index.
       DATA(lv_v) = COND i( WHEN lv_k = 1 OR lv_k = lv_size THEN 1
                            ELSE lt_prev[ lv_k - 1 ] + lt_prev[ lv_k ] ).
       APPEND lv_v TO lt_row.
     ENDDO.

     NEW-LINE.
     LOOP AT lt_row INTO DATA(lv_x).
       WRITE lv_x.
     ENDLOOP.
   ENDDO.
   """,
   [("Önceki satırı saklama", @"prev|onceki|old"), ("Kenarlar 1", @"=\s*1\s+OR|OR\s+\w+\s*=\s*\w+"), ("Komşu toplamı", @"-\s*1\s*\]\s*\+|\+\s*\w+\[")],
   "Bir önceki satırı ayrı bir tabloda tut; yeni satırın k. elemanı önceki satırın (k-1). ve k. elemanlarının toplamıdır."),

  new(45, Hard, "Algoritmalar", "Sıralı iki tabloyu birleştir",
   "Kendi içinde sıralı iki tabloyu, SORT kullanmadan, tek geçişte sıralı tek bir tabloda birleştir (merge).",
   """
   TYPES ty_num TYPE STANDARD TABLE OF i WITH EMPTY KEY.
   DATA(lt_a) = VALUE ty_num( ( 1 ) ( 4 ) ( 9 ) ( 12 ) ).
   DATA(lt_b) = VALUE ty_num( ( 2 ) ( 3 ) ( 10 ) ( 15 ) ( 20 ) ).
   """,
   "Çıktı:\n1 2 3 4 9 10 12 15 20",
   """
   DATA lt_m TYPE ty_num.
   DATA(lv_i) = 1.
   DATA(lv_j) = 1.

   WHILE lv_i <= lines( lt_a ) AND lv_j <= lines( lt_b ).
     IF lt_a[ lv_i ] <= lt_b[ lv_j ].
       lt_m = VALUE #( BASE lt_m ( lt_a[ lv_i ] ) ).
       lv_i = lv_i + 1.
     ELSE.
       lt_m = VALUE #( BASE lt_m ( lt_b[ lv_j ] ) ).
       lv_j = lv_j + 1.
     ENDIF.
   ENDWHILE.
   " Birinde kalanlar zaten sıralı: sona ekle
   APPEND LINES OF lt_a FROM lv_i TO lt_m.
   APPEND LINES OF lt_b FROM lv_j TO lt_m.

   LOOP AT lt_m INTO DATA(lv_n).
     WRITE lv_n.
   ENDLOOP.
   """,
   [("SORT kullanılmıyor", @"^(?![\s\S]*\bSORT\b)"), ("İki işaretçi", @"\w+\s*<=\s*lines\s*\([\s\S]*AND"), ("Kalanları ekleme", @"APPEND\s+LINES\s+OF|WHILE[\s\S]*WHILE")],
   "İki tablonun başında birer işaretçi tut; küçük olanı al ve onun işaretçisini ilerlet. Biri bitince diğerinin kalanını ekle."),

  new(46, Hard, "Nesne yönelimli", "Yığın (stack) sınıfı",
   "lcl_stack sınıfı yaz: push( ), pop( ), peek( ), is_empty( ), size( ). Boş yığında pop/peek lcx_empty istisnası fırlatsın. 1, 2, 3 ekleyip dört kez pop et; dördüncüde istisnayı yakala.",
   null,
   "Çıktı:\n3\n2\n1\nYığın boş",
   """
   CLASS lcx_empty DEFINITION INHERITING FROM cx_static_check.
   ENDCLASS.
   CLASS lcx_empty IMPLEMENTATION.
   ENDCLASS.

   CLASS lcl_stack DEFINITION.
     PUBLIC SECTION.
       METHODS push     IMPORTING iv_value TYPE i.
       METHODS pop      RETURNING VALUE(rv_value) TYPE i RAISING lcx_empty.
       METHODS peek     RETURNING VALUE(rv_value) TYPE i RAISING lcx_empty.
       METHODS is_empty RETURNING VALUE(rv_empty) TYPE abap_bool.
       METHODS size     RETURNING VALUE(rv_size)  TYPE i.
     PRIVATE SECTION.
       DATA mt_items TYPE STANDARD TABLE OF i WITH EMPTY KEY.
   ENDCLASS.

   CLASS lcl_stack IMPLEMENTATION.
     METHOD push.
       APPEND iv_value TO mt_items.
     ENDMETHOD.
     METHOD peek.
       IF mt_items IS INITIAL.
         RAISE EXCEPTION TYPE lcx_empty.
       ENDIF.
       rv_value = mt_items[ lines( mt_items ) ].
     ENDMETHOD.
     METHOD pop.
       rv_value = peek( ).
       DATA(lv_last) = lines( mt_items ).
       DELETE mt_items INDEX lv_last.
     ENDMETHOD.
     METHOD is_empty.
       rv_empty = xsdbool( mt_items IS INITIAL ).
     ENDMETHOD.
     METHOD size.
       rv_size = lines( mt_items ).
     ENDMETHOD.
   ENDCLASS.

   START-OF-SELECTION.
     DATA(lo_stack) = NEW lcl_stack( ).
     lo_stack->push( 1 ).
     lo_stack->push( 2 ).
     lo_stack->push( 3 ).
     TRY.
         DO 4 TIMES.
           WRITE / lo_stack->pop( ).
         ENDDO.
       CATCH lcx_empty.
         WRITE / 'Yığın boş'.
     ENDTRY.
   """,
   [("Private iç tablo", @"PRIVATE\s+SECTION[\s\S]*TABLE\s+OF"), ("RAISE EXCEPTION", @"RAISE\s+EXCEPTION"), ("Son elemanı silme", @"DELETE\s+\w+\s+INDEX"), ("xsdbool / IS INITIAL", @"xsdbool|IS\s+INITIAL")],
   "pop( ) önce peek( ) çağırırsa boşluk kontrolü tek yerde kalır. xsdbool( ) mantıksal ifadeyi abap_bool'a çevirir."),

  new(47, Hard, "Metin", "En sık geçen 3 kelime",
   "Metindeki noktalama işaretlerini at, küçük harfe çevir, kelimeleri say ve en sık geçen 3 kelimeyi adetleriyle yaz. Adet eşitse alfabetik sırala.",
   "PARAMETERS p_text TYPE c LENGTH 200 LOWER CASE.",
   "Girdi: 'Kod yaz, kod oku. Kod yaz ve test et; test et!'\nÇıktı:\nkod 3\net 2\ntest 2",
   """
   TYPES: BEGIN OF ty_wc,
            word  TYPE string,
            count TYPE i,
          END OF ty_wc.
   DATA lt_wc   TYPE HASHED TABLE OF ty_wc WITH UNIQUE KEY word.
   DATA lt_list TYPE STANDARD TABLE OF ty_wc WITH EMPTY KEY.
   DATA ls_wc   TYPE ty_wc.

   DATA(lv_text) = to_lower( p_text ).
   lv_text = replace( val = lv_text regex = `[^a-zçğıöşü ]` with = `` occ = 0 ).
   SPLIT lv_text AT space INTO TABLE DATA(lt_words).
   DELETE lt_words WHERE table_line IS INITIAL.

   LOOP AT lt_words INTO DATA(lv_word).
     ls_wc = VALUE #( word = lv_word count = 1 ).
     COLLECT ls_wc INTO lt_wc.
   ENDLOOP.

   lt_list = lt_wc.
   SORT lt_list BY count DESCENDING word ASCENDING.
   LOOP AT lt_list INTO ls_wc TO 3.
     WRITE: / ls_wc-word, ls_wc-count.
   ENDLOOP.
   """,
   [("Noktalamayı atma", @"regex|pcre|TRANSLATE|REPLACE"), ("Kelimeye ayırma", @"SPLIT"), ("Sayma (COLLECT / hash)", @"COLLECT|HASHED"), ("Adete göre sıralama", @"SORT[\s\S]*DESCENDING"), ("İlk 3", @"TO\s+3|FROM\s+1\s+TO\s+3|>\s*3|<=\s*3")],
   "Boşluklar art arda gelirse SPLIT boş kelimeler üretir; onları sil. Hash tablo sıralanamaz: sıralamak için standart tabloya kopyala."),

  new(48, Hard, "Tarih", "İki tarih arasındaki iş günü",
   "İki tarih arasındaki (ikisi de dahil) hafta içi gün sayısını bul. Takvim fonksiyonu kullanma: 01.01.1900'ün pazartesi olduğunu bilerek günü hesapla.",
   """
   PARAMETERS: p_from TYPE d,
               p_to   TYPE d.
   """,
   "Girdi: p_from = 23.11.2026, p_to = 29.11.2026\nÇıktı:\nİş günü: 5",
   """
   DATA lv_count TYPE i.
   DATA(lv_day) = p_from.
   WHILE lv_day <= p_to.
     " 0 = pazartesi ... 5 = cumartesi, 6 = pazar
     DATA(lv_wd) = ( lv_day - CONV d( '19000101' ) ) MOD 7.
     IF lv_wd < 5.
       lv_count = lv_count + 1.
     ENDIF.
     lv_day = lv_day + 1.
   ENDWHILE.
   WRITE |İş günü: { lv_count }|.
   """,
   [("Tarih farkı", @"-\s*(CONV\s+d|\w+)"), ("MOD 7", @"MOD\s+7"), ("Günü ilerletme", @"\+\s*1")],
   "d tipinde iki tarihin farkı gün sayısıdır. '19000101' metnini CONV d( ) ile tarihe çevirmezsen hesapta 19.000.101 sayısı olarak kullanılır."),

  new(49, Hard, "Algoritmalar", "Tekrarsız en uzun alt metin",
   "Metnin içinde hiçbir karakteri tekrar etmeyen en uzun bitişik parçayı ve uzunluğunu bul. Kayan pencere (sliding window) kullan.",
   "PARAMETERS p_text TYPE c LENGTH 60 LOWER CASE.",
   "Girdi: 'abcabcbb' → abc (3)\nGirdi: 'pwwkew' → wke (3)",
   """
   DATA(lv_s) = CONV string( p_text ).
   DATA(lv_len) = strlen( lv_s ).
   DATA: lv_start      TYPE i,
         lv_best       TYPE i,
         lv_best_start TYPE i.

   DO lv_len TIMES.
     DATA(lv_i) = sy-index - 1.
     DATA(lv_ch) = substring( val = lv_s off = lv_i len = 1 ).
     " Karakter pencerede varsa pencereyi onun bir sağından başlat
     DATA(lv_window) = substring( val = lv_s off = lv_start len = lv_i - lv_start ).
     FIND lv_ch IN lv_window MATCH OFFSET DATA(lv_pos).
     IF sy-subrc = 0.
       lv_start = lv_start + lv_pos + 1.
     ENDIF.
     IF lv_i - lv_start + 1 > lv_best.
       lv_best = lv_i - lv_start + 1.
       lv_best_start = lv_start.
     ENDIF.
   ENDDO.

   WRITE |{ substring( val = lv_s off = lv_best_start len = lv_best ) } ({ lv_best })|.
   """,
   [("Pencere başlangıcı", @"start"), ("Pencerede arama", @"FIND|find\s*\(|CA\b|line_exists"), ("En iyiyi saklama", @"best|max|enuzun")],
   "Pencere [start, i]: yeni karakter pencerede varsa start'ı o karakterin bir sağına kaydır. Her adımda pencere boyunu en iyiyle karşılaştır."),

  new(50, Hard, "Raporlama", "Doluluk raporu (SALV)",
   "Seçim ekranında havayolu aralığı (SELECT-OPTIONS) al. SFLIGHT'tan uçuşları oku, her uçuş için doluluk yüzdesini (seatsocc / seatsmax * 100) hesapla ve cl_salv_table ile ALV olarak göster. Sütun genişlikleri otomatik olsun, doluluk sütununun başlığı 'Doluluk %' olsun.",
   """
   DATA gv_carrid TYPE sflight-carrid.
   SELECT-OPTIONS s_carr FOR gv_carrid.
   """,
   "Çıktı: carrid, connid, fldate, seatsmax, seatsocc ve Doluluk % sütunlu bir ALV listesi.",
   """
   TYPES: BEGIN OF ty_out,
            carrid    TYPE sflight-carrid,
            connid    TYPE sflight-connid,
            fldate    TYPE sflight-fldate,
            seatsmax  TYPE sflight-seatsmax,
            seatsocc  TYPE sflight-seatsocc,
            occupancy TYPE p LENGTH 5 DECIMALS 1,
          END OF ty_out.
   DATA lt_out TYPE STANDARD TABLE OF ty_out WITH EMPTY KEY.

   START-OF-SELECTION.
     SELECT carrid, connid, fldate, seatsmax, seatsocc
       FROM sflight
       WHERE carrid IN @s_carr
       ORDER BY carrid, connid, fldate
       INTO TABLE @DATA(lt_flights).

     LOOP AT lt_flights INTO DATA(ls_flight).
       DATA(ls_out) = CORRESPONDING ty_out( ls_flight ).
       IF ls_flight-seatsmax > 0.
         ls_out-occupancy = ls_flight-seatsocc * 100 / ls_flight-seatsmax.
       ENDIF.
       APPEND ls_out TO lt_out.
     ENDLOOP.

     TRY.
         cl_salv_table=>factory( IMPORTING r_salv_table = DATA(lo_alv)
                                 CHANGING  t_table      = lt_out ).
         lo_alv->get_columns( )->set_optimize( abap_true ).
         lo_alv->get_columns( )->get_column( 'OCCUPANCY' )->set_long_text( 'Doluluk %' ).
         lo_alv->get_functions( )->set_all( abap_true ).
         lo_alv->display( ).
       CATCH cx_salv_msg cx_salv_not_found INTO DATA(lx_error).
         MESSAGE lx_error TYPE 'I'.
     ENDTRY.
   """,
   [("WHERE carrid IN @s_carr", @"IN\s+@?\s*s_carr"), ("Sıfıra bölme kontrolü", @"seatsmax\s*(>|<>|NE|GT)\s*0|seatsmax\s+IS\s+NOT\s+INITIAL"), ("cl_salv_table=>factory", @"cl_salv_table\s*=>\s*factory"), ("set_optimize", @"set_optimize"), ("display( )", @"display\s*\(")],
   "Hesap sonucu p tipindeki alana yazıldığı için ondalık korunur. seatsmax 0 olan uçuşta bölme hatası (CX_SY_ZERODIVIDE) alırsın; önce kontrol et."),
 ];
}
