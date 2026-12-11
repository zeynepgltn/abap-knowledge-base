using System.Text.RegularExpressions;
using ABAPKnowledgeBase.Data;

namespace ABAPKnowledgeBase.Services;

/// <summary>Not yazılırken kategori önerisi. Uygulama bu arayüzü kullanır; kendi modelini (ör. notlardan öğrenen bir sınıflandırıcı)
/// yazarsan Program.cs'teki kaydı onunla değiştirmen yeterli.</summary>
public interface ICategorySuggester {
 /// <summary>En uygun kategori ya da önerecek kadar işaret yoksa null. categories: (Id, Ad) listesi.</summary>
 CategorySuggestion? Suggest(string? title, string? body, string? code, IReadOnlyList<(int Id, string Name)> categories);
}

/// <summary>Öneri: kategori, 0-1 arası güven (en iyi puanın toplam puana oranı), eşleşen ipuçları (en güçlüleri önce)
/// ve puanı yakın olan ikinci seçenek (varsa).</summary>
public sealed record CategorySuggestion(int CategoryId, string Name, double Confidence, IReadOnlyList<string> Hits, IReadOnlyList<(int Id, string Name)> Alternatives);

/// <summary>
/// Kural tabanlı öneri (öğrenme yok): her kategorinin elle yazılmış ABAP ipucu kelimeleri var (işlem kodları, sınıf / fonksiyon adları,
/// anahtar sözcükler). Başlık, açıklama ve koddaki eşleşmeler ağırlıklarıyla toplanır; en yüksek puanlı kategori önerilir.
/// "Projeler" önerilmez (firmaya ait notu metinden ayırt edecek işaret yok).
/// </summary>
public sealed class KeywordCategorySuggester : ICategorySuggester {
 private const int MinScore = 4;          // bunun altı "emin değilim": öneri yok
 private const int TitleWeight = 3;       // başlıktaki eşleşme metindekinden güçlü
 private const int MaxRepeat = 3;         // aynı kelime en fazla 3 kez sayılır (uzun kod tek kelimeyle kazanmasın)
 private const int Specific = 3;          // bu ağırlıktaki kelimeler kategoriye özgü; daha zayıfları (append, select...) her kodda geçer
 private const double CloseRatio = 0.7;   // ikinci kategori en iyinin %70'ine ulaşıyorsa o da seçenek olarak gösterilir

 // Kelime:ağırlık (yazılmazsa 1). Küçük harf; Türkçe İ/ı → i (TextMatch.Fold). Kelime sınırıyla aranır.
 private static readonly Dictionary<string, string> Rules = new() {
  ["ABAP Temelleri"] = """
   types, constants, parameters:2, select-options:2, start-of-selection:3, end-of-selection:3, initialization:2, at selection-screen:2,
   concatenate:2, split:2, condense:3, translate:2, replace:2, strlen:3, shift:2, overlay:2, sy-datum:2, sy-uzeit:2, sy-subrc,
   message:2, text-symbol:3, metin sembol:3, değişken:2, veri tipi:2, type p:2, decimals:2, packed:2, string template:3, perform:2,
   form:1, include:1, makro:3, define:1, write:2, conversion_exit:3, alpha:2, tarih:2, saat:1, operatör:2, if, case:2, while:2, do:1,
   check:1, exit:1, continue:1, string:1, numc:2, char:1, offset:2, uzunluk:2
   """,
  ["Internal Table ve Modern ABAP"] = """
   internal table:3, itab:3, loop at:2, read table:3, append:2, insert:1, modify:1, delete:1, sort:2, collect:3, binary search:3,
   sorted table:3, hashed table:3, standard table:2, with key:2, with table key:3, field-symbol:3, field-symbols:3, assigning:3,
   reference into:3, value #:3, corresponding #:3, corresponding:2, reduce:3, filter #:3, for:1, line_exists:3, line_index:3, lines(:3,
   group by:2, loop at group:3, new #:2, conv #:3, cond #:3, switch #:3, inline:2, data(:2, ranges:2, range:1, tablo tipi:2, satır:1,
   clear:1, refresh:2, free:2, default key:3, secondary key:3, base:2
   """,
  ["SQL, CDS ve Dictionary"] = """
   select:2, from:1, where:1, inner join:3, left outer join:3, join:2, for all entries:3, up to:2, into table:2, into corresponding:3,
   single:1, order by:2, having:3, count(:2, sum(:2, cds:3, define view:3, define view entity:3, @abapcatalog:3, @accesscontrol:3, association:3,
   annotation:2, se11:3, se14:3, tablo:1, veritabanı:2, database:2, dbtab:3, sm30:2, table maintenance:3, bakım görünümü:3, data element:3,
   domain:2, search help:2, arama yardımı:2, view:1, index:1, primary key:2, foreign key:3, lock object:3, enqueue:3, dequeue:3,
   append structure:3, include structure:2, commit work:1, update:1, open sql:3, native sql:3, exec sql:3, amdp:3, hana:2, client specified:3,
   transparent table:3, mandt:2
   """,
  ["Nesne Yönelimli ABAP"] = """
   class:2, endclass:3, method:2, methods:2, endmethod:1, interface:2, interfaces:2, inheriting from:3, redefinition:3, abstract:3, final:1,
   constructor:3, class_constructor:3, create object:2, me->:2, =>:1, ->:1, public section:3, private section:3, protected section:3,
   class-methods:3, class-data:3, instance:2, event:2, events:2, raise event:3, set handler:3, singleton:3, polymorphism:3, polimorfizm:3,
   kalıtım:3, inheritance:3, ?=:3, casting:2, downcast:3, upcast:3, se24:3, lcl_:2, zcl_:1, friends:3, nesne:2, oop:3, oo:2, encapsulation:3,
   cx_:1, raise exception:2, exception class:3
   """,
  ["ALV ve Ekran İşlemleri"] = """
   alv:3, cl_salv_table:3, salv:3, reuse_alv:3, reuse_alv_grid_display:3, reuse_alv_list_display:3, cl_gui_alv_grid:3, fieldcat:3,
   fieldcatalog:3, slis:3, lvc_:3, lvc_s_layo:3, lvc_t_fcat:3, set_table_for_first_display:3, layout:1, toolbar:2, hotspot:3, double_click:3,
   user_command:3, pf-status:3, gui status:3, set pf-status:3, screen:1, dynpro:3, call screen:3, pbo:3, pai:3, module:1, se51:3, se41:3,
   selection-screen:2, container:2, cl_gui_custom_container:3, cl_gui_docking_container:3, popup:2, ekran:2, f4:2, varyant:1, variant:1,
   ok_code:3, sy-ucomm:3, loop at screen:3, modify screen:3, table control:3, subscreen:3, tabstrip:3
   """,
  ["Fonksiyonlar, BAPI ve Entegrasyon"] = """
   bapi:3, bapi_transaction_commit:3, bapiret2:3, call function:2, function module:3, fonksiyon:2, se37:3, rfc:3, destination:2, sm59:3,
   idoc:3, we02:3, we05:3, we19:3, we20:3, bd87:3, ale:2, odata:3, segw:3, gateway:3, /iwfnd:3, rest:2, http:2, cl_http_client:3, json:2,
   xml:2, /ui2/cl_json:3, web service:3, soap:3, proxy:2, sproxy:3, bdc:3, call transaction:3, batch input:3, lsmw:3, user exit:3,
   badi:3, enhancement:2, enhancement-point:3, implicit enhancement:3, importing:1, exporting:1, tables:1, exceptions:1, in update task:3,
   in background task:3, starting new task:3, entegrasyon:2, integration:2
   """,
  ["Forms ve Yazdırma"] = """
   smartform:3, smartforms:3, ssf_function_module_name:3, adobe:3, adobe form:3, sfp:3, fp_job_open:3, fp_function_module_name:3,
   fp_job_close:3, sapscript:3, se71:3, spool:3, sp01:3, sp02:3, yazdır:3, yazdırma:3, print:2, printer:2, yazıcı:3, pdf:2, otf:3,
   convert_otf:3, çıktı:2, nast:3, nace:3, output type:3, çıktı tipi:3, barcode:3, barkod:3, logo:2, se78:3, smartstyles:3, text module:3,
   window:2, page:1, sayfa düzeni:2, form:1, layout:1, ssfctrlop:3, ssfcompop:3
   """,
  ["Excel, Dosya ve Mail"] = """
   excel:3, xlsx:3, xls:3, csv:3, gui_upload:3, gui_download:3, cl_gui_frontend_services:3, file_open_dialog:3, alsm_excel_to_internal_table:3,
   text_convert_xls_to_sap:3, abap2xlsx:3, zcl_excel:3, xlsx workbench:3, zxlwb:3, open dataset:3, read dataset:3, transfer:1, close dataset:3,
   al11:3, dosya:2, file:2, upload:2, download:2, mail:3, e-posta:3, eposta:3, cl_bcs:3, so_new_document_att_send_api1:3, add_attachment:3,
   attachment:3, ek:1, solix:3, xstring:2, binary:2, codepage:3, utf-8:2, scot:3, sost:3, so_filename:3, cl_document_bcs:3, send_request:3,
   tab-delimited:3, cr_lf:3
   """,
  ["Debug ve Hatalar"] = """
   debug:3, debugger:3, debugging:3, breakpoint:3, break-point:3, /h:3, watchpoint:3, st22:3, dump:3, short dump:3, runtime error:3,
   sm21:3, st05:3, sql trace:3, se30:3, sat:3, st12:3, performans:2, performance:2, hata:2, error:1, sm50:3, sm66:3, slg1:3,
   checkpoint:2, assert:2, log-point:3, update debugging:3, system debugging:3, external breakpoint:3, sy-subrc:1, çözüm:1, neden:1
   """,
  ["SAP Araçları ve Transport"] = """
   transport:3, request:2, se09:3, se10:3, stms:3, se01:3, se80:3, se38:2, se93:3, tcode:2, işlem kodu:2, package:2, paket:2, se21:3,
   sm37:3, sm36:3, background job:3, job:2, arka plan:2, se16:3, se16n:3, snote:3, sap note:3, abapgit:3, git:2, eclipse:3, adt:3,
   pretty printer:3, code inspector:3, sci:3, atc:3, slin:3, se18:3, se19:3, smod:3, cmod:3, su01:3, su53:3, pfcg:3, authorization:2,
   yetki:2, authority-check:3, number range:3, snro:3, spro:3, customizing:3, client:2, mandant:3, scc1:3, scc4:3, sm12:3, sm04:3,
   version management:3, versiyon:2
   """,
  [CategorySeed.Btp] = """
   btp:3, cloud foundry:3, cap:2, rap:3, behavior definition:3, behavior implementation:3, managed:2, unmanaged:2, steampunk:3,
   abap cloud:3, business application studio:3, fiori elements:3, service binding:3, service definition:3, cloud connector:3,
   destination service:3, xsuaa:3, hana cloud:3, kyma:3, subaccount:3, global account:3, eml:3, modify entities:3, read entities:3
   """,
 };

 private sealed record Term(string Text, int Weight, Regex Pattern);
 private static readonly Dictionary<string, List<Term>> Terms = Rules.ToDictionary(r => r.Key, r => Parse(r.Value), StringComparer.OrdinalIgnoreCase);

 private static List<Term> Parse(string spec) =>
  spec.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(item => {
   var colon = item.LastIndexOf(':');
   var (text, weight) = colon > 0 && int.TryParse(item[(colon + 1)..], out var w) ? (item[..colon].Trim(), w) : (item, 1);
   text = TextMatch.Fold(text);
   // Harf/rakamla başlayan ya da biten kelime, daha uzun bir kelimenin parçası olarak sayılmaz ("ek" ≠ "ekran", "cap" ≠ "capture").
   var start = char.IsLetterOrDigit(text[0]) ? @"(?<![\p{L}\p{N}_])" : "";
   var end = char.IsLetterOrDigit(text[^1]) ? @"(?![\p{L}\p{N}_])" : "";
   return new Term(text, weight, new Regex(start + Regex.Escape(text).Replace(@"\ ", @"\s+") + end, RegexOptions.CultureInvariant | RegexOptions.Compiled));
  }).ToList();

 public CategorySuggestion? Suggest(string? title, string? body, string? code, IReadOnlyList<(int Id, string Name)> categories) {
  var head = TextMatch.Fold(NoteBody.Plain(title ?? ""));
  // Açıklamadaki ``` kod blokları da kod sayılır (çoğu notta kod oradadır), "ABAP kodu" alanıyla birlikte.
  var parts = NoteBody.Parse(body);
  var text = TextMatch.Fold(NoteBody.Plain(string.Join("\n", parts.Where(p => p.Kind is not NoteBody.Kind.Code).Select(p => p.Text))));
  var src = TextMatch.Fold(NoteBody.Plain(string.Join("\n", parts.Where(p => p.Kind is NoteBody.Kind.Code).Select(p => p.Text).Append(code ?? ""))));
  if (head.Length + text.Trim().Length + src.Trim().Length < 3) return null;
  var scored = new List<(int Id, string Name, int Score, List<(string Term, int Points)> Hits)>();
  foreach (var (id, name) in categories) {
   if (!Terms.TryGetValue(name, out var terms)) continue;
   var hits = new List<(string, int)>();
   foreach (var t in terms) {
    // Kodda genel kelimeler (ağırlığı 3'ten az) bir kez sayılır: hemen her programda geçen "select", "append" konuyu belirlemez.
    var inCode = Math.Min(t.Pattern.Matches(src).Count, t.Weight >= Specific ? MaxRepeat : 1);
    var points = (t.Pattern.IsMatch(head) ? TitleWeight * t.Weight : 0) + (Math.Min(t.Pattern.Matches(text).Count, MaxRepeat) + inCode) * t.Weight;
    if (points > 0) hits.Add((t.Text, points));
   }
   var score = hits.Sum(h => h.Item2);
   if (score > 0) scored.Add((id, name, score, hits));
  }
  if (scored.Count == 0) return null;
  scored.Sort((a, b) => b.Score.CompareTo(a.Score));
  var best = scored[0];
  if (best.Score < MinScore) return null;
  var alternatives = scored.Skip(1).Take(1).Where(s => s.Score >= best.Score * CloseRatio).Select(s => (s.Id, s.Name)).ToList();
  return new CategorySuggestion(best.Id, best.Name, Math.Round((double)best.Score / scored.Sum(s => s.Score), 2),
   best.Hits.OrderByDescending(h => h.Points).Take(4).Select(h => h.Term).ToList(), alternatives);
 }
}
