using System.Net;
using System.Text;
using Microsoft.AspNetCore.Html;
using System.Text.RegularExpressions;
namespace ABAPKnowledgeBase.Services;

/// <summary>
/// Not gövdesindeki basit işaretleri parçalara ayırır:
///  ``` ile açılıp kapanan satırlar kod bloğudur,
///  tek başına "[resim:3]" satırı notun 3. resmidir ("[resim:3 50%]": metin genişliğinin %50'si),
///  "| a | b |" ile başlayıp biten ve ikinci satırı "|---|---|" olan ardışık satırlar tablodur (Gemini/web'den yapıştırılan tablolar
///  site.js'te bu biçime çevrilir), geri kalanı düz metindir.
///  Metindeki ⟦...⟧ sarı, ⟪...⟫ kırmızı fosforlu kalem vurgusu, ⟬...⟭ altı çizili metindir (metni fareyle seçince çıkan balondan eklenir).
///  Bir karakter tek biçimdedir: altını çizmek o kısmın vurgusunu kaldırır (ya da tersi).
/// Görünüm her parçayı ayrı çizer; metin her zaman HTML olarak kodlanır.
/// </summary>
public static partial class NoteBody {
 public enum Kind { Text, Code, Image, Table }
 // Start/Length: parçanın metninin, satır sonları "\n"e çevrilmiş gövdedeki yeri (vurgu eklerken kullanılır).
 // Width: resmin metin alanına göre yüzde genişliği; null = resmin kendi boyu (en fazla alan genişliği).
 // Gap: parçadan önce bırakılan boş satır sayısı (editördeki boşluk okurken de görünsün diye).
 public sealed record Segment(Kind Kind, string Text, int ImageOrder = 0, int Start = 0, int Length = 0, int? Width = null, int Gap = 0);
 public const int MinImageWidth = 10, MaxImageWidth = 100, MaxGap = 6;
 // Vurgu işaretleri. "==" seçilmedi: notlarda "=====" satırları ve JavaScript karşılaştırmaları var.
 public const char MarkOpen = '⟦', MarkClose = '⟧';      // sarı
 public const char RedOpen = '⟪', RedClose = '⟫';        // kırmızı
 public const char UnderOpen = '⟬', UnderClose = '⟭';    // altı çizili
 public const int NoColor = 0, Yellow = 1, Red = 2, Underline = 3;
 private static char OpenOf(int color) => color switch { Red => RedOpen, Underline => UnderOpen, _ => MarkOpen };
 private static char CloseOf(int color) => color switch { Red => RedClose, Underline => UnderClose, _ => MarkClose };
 public static int ColorOf(string? name) => name switch { "red" => Red, "underline" => Underline, _ => Yellow };

 [GeneratedRegex(@"^\s*\[resim:(\d+)(?:\s+(\d{1,3})\s*%)?\]\s*$")]
 private static partial Regex ImageLine();
 [GeneratedRegex(@"^\s*\|.*\|\s*$")]
 private static partial Regex TableLine();
 [GeneratedRegex(@"^\s*\|?(\s*:?-{3,}:?\s*\|)+\s*(:?-{3,}:?\s*)?\|?\s*$")]
 private static partial Regex TableSeparator();

 /// <summary>Tablo parçasının satırları (ayraç satırı hariç) ve ilk satırın başlık olup olmadığı.</summary>
 /// <summary>Tablo parçasının satırları (ayraç satırı hariç), ilk satırın başlık olup olmadığı ve sütun genişlikleri (%).
 /// Genişlik ayraç satırındaki tire sayısıdır ("|----------|------------------------------|" = %25/%75);
 /// hepsi eşitse (ör. "|---|---|") null: tablo içeriğe göre kendiliğinden genişler.</summary>
 public static (List<string[]> Rows, bool Header, double[]? Widths) TableRows(string text) {
  var lines = text.Split('\n');
  var rows = new List<string[]>();
  var header = lines.Length > 1 && TableSeparator().IsMatch(lines[1]);
  foreach (var (line, i) in lines.Select((l, i) => (l, i))) {
   if (TableSeparator().IsMatch(line)) continue;
   var t = line.Trim();
   if (t.StartsWith('|')) t = t[1..];
   if (t.EndsWith('|')) t = t[..^1];
   rows.Add(t.Split('|').Select(c => c.Trim()).ToArray());
  }
  // Eksik hücreler boş doldurulur: her satır aynı sayıda sütun.
  var cols = rows.Count == 0 ? 0 : rows.Max(r => r.Length);
  double[]? widths = null;
  if (header) {
   var dashes = lines[1].Trim().Trim('|').Split('|').Select(c => c.Count(ch => ch == '-')).ToArray();
   if (dashes.Length == cols && cols > 1 && dashes.Distinct().Count() > 1) {
    double sum = dashes.Sum();
    widths = dashes.Select(d => Math.Round(d * 100 / sum, 2)).ToArray();
   }
  }
  return (rows.Select(r => r.Length == cols ? r : [.. r, .. Enumerable.Repeat("", cols - r.Length)]).ToList(), header, widths);
 }

 public static string Normalize(string? body) => (body ?? "").Replace("\r\n", "\n");

 public static IReadOnlyList<Segment> Parse(string? body) {
  var result = new List<Segment>();
  var buffer = new List<string>();
  var inCode = false;
  var pos = 0;          // satırın gövdedeki başlangıcı
  var bufferStart = 0;  // buffer'daki ilk satırın başlangıcı
  var gap = 0;          // atılan boş satırlar: sonraki parçanın üstünde boşluk olarak gösterilir
  void Add(Segment s) { result.Add(s with { Gap = result.Count == 0 ? 0 : Math.Min(gap, MaxGap) }); gap = 0; }
  // Tablo adayı satırlar: en az iki satır ve ikincisi ayraç satırıysa tablo olur, değilse düz metne katılır.
  var table = new List<string>(); var tableStart = 0;
  void EndTable() {
   if (table.Count == 0) return;
   if (table.Count >= 2 && TableSeparator().IsMatch(table[1])) {
    Flush(Kind.Text);
    var text = string.Join('\n', table);
    Add(new Segment(Kind.Table, text, 0, tableStart, text.Length));
   } else {
    if (buffer.Count == 0) bufferStart = tableStart;
    buffer.AddRange(table);
   }
   table.Clear();
  }
  void Flush(Kind kind) {
   var text = string.Join('\n', buffer);
   var lines = buffer.Count;
   buffer.Clear();
   var start = bufferStart;
   // Kod bloğunun içindeki boşluklar korunur; metinde baştaki/sondaki boş satırlar atılır (yerine Gap).
   if (kind == Kind.Text) {
    if (lines > 0 && text.Trim('\n').Length == 0) { gap += lines; return; }
    var lead = text.Length - text.TrimStart('\n').Length;
    var trail = text.Length - text.TrimEnd('\n').Length;
    text = text.Trim('\n');
    start += lead;
    gap += lead;
    if (text.Trim().Length > 0) { Add(new Segment(kind, text, 0, start, text.Length)); gap = trail; }
    return;
   }
   if (text.Trim().Length > 0) Add(new Segment(kind, text, 0, start, text.Length));
  }
  foreach (var raw in Normalize(body).Split('\n')) {
   var lineStart = pos; pos += raw.Length + 1;
   if (!inCode && TableLine().IsMatch(raw)) {
    if (table.Count == 0) tableStart = lineStart;
    table.Add(raw);
    continue;
   }
   EndTable();
   if (raw.TrimStart().StartsWith("```")) {
    Flush(inCode ? Kind.Code : Kind.Text);
    inCode = !inCode;
    continue;
   }
   var image = inCode ? null : ImageLine().Match(raw);
   if (image is { Success: true }) {
    Flush(Kind.Text);
    int? width = image.Groups[2].Success ? Math.Clamp(int.Parse(image.Groups[2].Value), MinImageWidth, MaxImageWidth) : null;
    Add(new Segment(Kind.Image, "", int.Parse(image.Groups[1].Value), Width: width));
    continue;
   }
   if (buffer.Count == 0) bufferStart = lineStart;
   buffer.Add(raw);
  }
  EndTable();
  // Kapanmamış kod bloğu da kod olarak gösterilir.
  Flush(inCode ? Kind.Code : Kind.Text);
  return result;
 }

 /// <summary>
 /// Gövdedeki "[resim:order]" satırlarının genişliğini değiştirir (kod blokları hariç). width null ise yüzde yazılmaz
 /// (resim kendi boyunda, en fazla alan genişliğinde); 100 = alanın tamamı (küçük resim büyütülür). Resim satırı yoksa null döner.
 /// </summary>
 public static string? SetImageWidth(string? body, int order, int? width) {
  var token = width is null ? $"[resim:{order}]" : $"[resim:{order} {Math.Clamp(width.Value, MinImageWidth, MaxImageWidth)}%]";
  var lines = Normalize(body).Split('\n');
  var inCode = false; var found = false;
  for (var i = 0; i < lines.Length; i++) {
   if (lines[i].TrimStart().StartsWith("```")) { inCode = !inCode; continue; }
   if (inCode) continue;
   var m = ImageLine().Match(lines[i]);
   if (m.Success && int.Parse(m.Groups[1].Value) == order) { lines[i] = token; found = true; }
  }
  return found ? string.Join('\n', lines) : null;
 }

 /// <summary>Metni vurgu rengine göre parçalara böler (0 = vurgusuz); işaretler atılır. Kapanmamış işaret düz metin sayılır.</summary>
 public static List<(string Text, int Color)> Runs(string text) {
  var runs = new List<(string, int)>();
  var i = 0;
  while (i < text.Length) {
   var open = text.IndexOfAny([MarkOpen, RedOpen, UnderOpen], i);
   var color = open < 0 ? NoColor : text[open] switch { RedOpen => Red, UnderOpen => Underline, _ => Yellow };
   var close = open < 0 ? -1 : text.IndexOf(CloseOf(color), open + 1);
   if (open < 0 || close < 0) { runs.Add((text[i..], NoColor)); break; }
   if (open > i) runs.Add((text[i..open], NoColor));
   if (close > open + 1) runs.Add((text[(open + 1)..close], color));
   i = close + 1;
  }
  return runs;
 }

 /// <summary>İşaretsiz metin (quiz, arama pasajı vb. için).</summary>
 public static string Plain(string? text) =>
  string.IsNullOrEmpty(text) ? text ?? "" : string.Concat(text.Where(c => c is not (MarkOpen or MarkClose or RedOpen or RedClose or UnderOpen or UnderClose)));

 /// <summary>
 /// Bir metin parçasında (gövdedeki metin ya da kod bölümü) [start, end) aralığını vurgular ya da vurguyu kaldırır.
 /// Konumlar işaretsiz metindedir. Geçersiz istek için null döner; aksi halde yeni gövde.
 /// </summary>
 public static string? SetMark(string? body, int segmentIndex, int start, int end, bool on, int color = Yellow) {
  var normalized = Normalize(body);
  var segments = Parse(normalized);
  if (segmentIndex < 0 || segmentIndex >= segments.Count || segments[segmentIndex].Kind is Kind.Image or Kind.Table) return null;
  var seg = segments[segmentIndex];
  return SetMarkText(seg.Text, start, end, on, color) is { } text ? normalized[..seg.Start] + text + normalized[(seg.Start + seg.Length)..] : null;
 }

 /// <summary>Tek bir metnin tamamında (ör. notun ayrı "ABAP kodu" alanı) vurgu ekler/kaldırır. Aynı renkteki bitişik vurgular birleşir;
 /// başka renkteki vurgunun üstüne gelen kısım yeni rengi alır.</summary>
 public static string? SetMarkText(string? source, int start, int end, bool on, int color = Yellow) {
  var runs = Runs(Normalize(source));
  var plain = string.Concat(runs.Select(r => r.Text));
  if (start < 0 || end > plain.Length || start >= end) return null;
  var mask = new int[plain.Length];
  var k = 0;
  foreach (var (text, c) in runs) { for (var j = 0; j < text.Length; j++) mask[k++] = c; }
  // Seçimin başındaki/sonundaki boşluklar vurgulanmaz.
  if (on) { while (start < end && char.IsWhiteSpace(plain[start])) start++; while (end > start && char.IsWhiteSpace(plain[end - 1])) end--; }
  if (start >= end) return null;
  var value = on ? (color is Red or Underline ? color : Yellow) : NoColor;
  for (var j = start; j < end; j++) mask[j] = value;
  var sb = new StringBuilder();
  for (var j = 0; j < plain.Length; j++) {
   if (mask[j] != NoColor && (j == 0 || mask[j - 1] != mask[j])) sb.Append(OpenOf(mask[j]));
   sb.Append(plain[j]);
   if (mask[j] != NoColor && (j == plain.Length - 1 || mask[j + 1] != mask[j])) sb.Append(CloseOf(mask[j]));
  }
  return sb.ToString();
 }

 /// <summary>Metni vurgulu çizer: her parça data-o (işaretsiz metindeki konum) taşır; site.js seçimi buradan hesaplar.</summary>
 public static IHtmlContent RenderRuns(string? text) {
  var sb = new StringBuilder(); var offset = 0;
  foreach (var (run, color) in Runs(Normalize(text))) {
   var encoded = WebUtility.HtmlEncode(run);
   sb.Append(color != NoColor
    ? $"<mark class=\"hl{color switch { Red => " hl-red", Underline => " hl-u", _ => "" }}\" data-o=\"{offset}\" title=\"{(color == Underline ? "Alt çizgiyi" : "Vurguyu")} kaldırmak için tıkla\">{encoded}</mark>"
    : $"<span data-o=\"{offset}\">{encoded}</span>");
   offset += run.Length;
  }
  return new HtmlString(sb.ToString());
 }

}
