using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using ABAPKnowledgeBase.Data;
using ABAPKnowledgeBase.Models;
using Microsoft.EntityFrameworkCore;
namespace ABAPKnowledgeBase.Services;

// Bir firmanın (Projeler › firma) bütün sayfalarını ZIP olarak dışa aktarır; uygulama olmadan okunabilsin diye:
//   index.html             : sayfa listesi (alt kategoriye göre), çift tıklayınca tarayıcıda açılır
//   sayfalar/NNN-ad.html   : her sayfa; metin, kod blokları, resimler, ABAP kodu, etiket, kaynak, ipuçları
//   resimler/<not>-<sıra>  : sayfalardaki resimler
//   notlar.json            : ham veri (gövde, kod, etiket, kaynak, ipucu, tarihler, resim dosyaları)
// Proje canlıya geçince sayfalar USB'ye alınıp veritabanından silinebilsin diye (NotesController.ExportCompany / DeleteCompanyWithNotes).
public static partial class CompanyExport {
 public sealed record Result(string FileName, byte[] Zip, int Pages, int Images);

 public static async Task<Result?> BuildAsync(NotesDbContext db, int companyId) {
  var company = await db.Companies.AsNoTracking().FirstOrDefaultAsync(c => c.Id == companyId);
  if (company is null) return null;
  var notes = await db.Notes.AsNoTracking().Where(n => n.CompanyId == companyId)
   .Include(n => n.Category).Include(n => n.Subcategory).Include(n => n.Images)
   .Include(n => n.NoteTags).ThenInclude(t => t.Tag).Include(n => n.NoteSources).ThenInclude(s => s.Source)
   .AsSplitQuery().OrderBy(n => n.SortOrder).ThenBy(n => n.Id).ToListAsync();
  var ids = notes.Select(n => n.Id).ToList();
  var tips = (await db.NoteTips.AsNoTracking().Where(t => ids.Contains(t.NoteId)).OrderBy(t => t.SortOrder).ThenBy(t => t.Id).ToListAsync())
   .GroupBy(t => t.NoteId).ToDictionary(g => g.Key, g => g.Select(t => t.Text).ToList());

  var now = DateTime.Now;
  using var ms = new MemoryStream();
  var imageCount = 0;
  using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true)) {
   var pages = new List<(Note Note, string File)>();
   var json = new List<object>();
   var no = 0;
   foreach (var n in notes) {
    var file = $"sayfalar/{++no:000}-{Slug(n.Title)}.html";
    pages.Add((n, file));
    // Resimler: notun sırasına göre dosya adı; sayfadaki [resim:N] satırları bunlara bağlanır.
    var imageFiles = new Dictionary<int, string>();
    foreach (var img in n.Images.OrderBy(i => i.Order)) {
     var name = $"resimler/{n.Id}-{img.Order}.{Ext(img.ContentType)}";
     imageFiles[img.Order] = name;
     await Write(zip, name, img.Data);
     imageCount++;
    }
    var noteTips = tips.GetValueOrDefault(n.Id) ?? [];
    await Write(zip, file, Encoding.UTF8.GetBytes(Page(company.Name, n, imageFiles, noteTips, now)));
    json.Add(new {
     n.Id, n.Title, Body = n.Body, n.Code,
     Category = n.Category?.Name, Subcategory = n.Subcategory?.Name, Company = company.Name,
     Tags = n.TagNames.ToList(), Sources = n.SourceList.Select(NoteLinks.FormatSource).ToList(),
     Tips = noteTips, n.CreatedAt, n.UpdatedAt, n.SortOrder, Page = file,
     Images = n.Images.OrderBy(i => i.Order).Select(i => new { i.Order, i.ContentType, File = imageFiles[i.Order], i.OcrText }).ToList(),
    });
   }
   await Write(zip, "index.html", Encoding.UTF8.GetBytes(Index(company.Name, pages, now)));
   await Write(zip, "notlar.json", JsonSerializer.SerializeToUtf8Bytes(new { Company = company.Name, ExportedAt = now, Pages = json },
    new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
  }
  return new Result($"{Slug(company.Name)}-sayfalar-{now:yyyyMMdd-HHmm}.zip", ms.ToArray(), notes.Count, imageCount);
 }

 private static async Task Write(ZipArchive zip, string name, byte[] data) {
  var entry = zip.CreateEntry(name, CompressionLevel.Optimal);
  await using var s = entry.Open();
  await s.WriteAsync(data);
 }

 private static string Ext(string contentType) => contentType switch {
  "image/jpeg" => "jpg", "image/gif" => "gif", "image/webp" => "webp", "image/bmp" => "bmp", _ => "png",
 };

 // Dosya adı: Türkçe harfler sadeleşir, harf/rakam dışı her şey "-" olur.
 public static string Slug(string text) {
  var s = text.Trim().Replace('ı', 'i').Replace('İ', 'I').Replace('ş', 's').Replace('Ş', 'S').Replace('ğ', 'g').Replace('Ğ', 'G')
   .Replace('ü', 'u').Replace('Ü', 'U').Replace('ö', 'o').Replace('Ö', 'O').Replace('ç', 'c').Replace('Ç', 'C');
  s = NonWord().Replace(s, "-").Trim('-');
  if (s.Length > 60) s = s[..60].TrimEnd('-');
  return s.Length == 0 ? "sayfa" : s;
 }
 [GeneratedRegex(@"[^A-Za-z0-9_]+")] private static partial Regex NonWord();

 private static string H(string? s) => WebUtility.HtmlEncode(s ?? "");

 // Vurgular (⟦sarı⟧, ⟪kırmızı⟫) <mark>, ⟬altı çizili⟭ <u> olur.
 private static string Runs(string text) {
  var sb = new StringBuilder();
  foreach (var (t, color) in NoteBody.Runs(text))
   sb.Append(color switch {
    NoteBody.NoColor => H(t),
    NoteBody.Underline => $"<u>{H(t)}</u>",
    _ => $"<mark class=\"{(color == NoteBody.Red ? "red" : "yellow")}\">{H(t)}</mark>"
   });
  return sb.ToString();
 }

 private const string Css = """
  :root { color-scheme: light dark; --bg:#fff; --text:#1d2330; --muted:#667085; --line:#e4e7ec; --code:#0f1420; --codetext:#e6e9ef; --accent:#2f6fde; }
  @media (prefers-color-scheme: dark) { :root { --bg:#14171d; --text:#e6e9ef; --muted:#98a2b3; --line:#2a2f3a; --code:#0b0e14; } }
  body { margin:0; background:var(--bg); color:var(--text); font:16px/1.65 system-ui,"Segoe UI",sans-serif; }
  main { max-width: 900px; margin: 0 auto; padding: 32px 24px 64px; }
  h1 { font-size: 1.9rem; line-height:1.2; margin: 6px 0 8px; overflow-wrap:anywhere; }
  h2 { font-size: 1.05rem; margin: 32px 0 10px; }
  .muted { color: var(--muted); font-size: 13px; }
  a { color: var(--accent); }
  .text { white-space: pre-wrap; overflow-wrap:anywhere; margin: 14px 0; }
  pre { background: var(--code); color: var(--codetext); padding: 16px 18px; border-radius: 6px; overflow-x:auto; font: 13.5px/1.55 Consolas,"Cascadia Mono",monospace; }
  figure { margin: 16px 0; } figure img { max-width:100%; height:auto; border:1px solid var(--line); border-radius:4px; }
  mark.yellow { background:#ffe58a; color:#1d2330; } mark.red { background:#ffb4ab; color:#1d2330; }
  ul.list { padding-left: 20px; } ul.list li { margin: 4px 0; }
  .meta { border-top:1px solid var(--line); margin-top: 32px; padding-top: 12px; font-size: 14px; }
  table { border-collapse: collapse; margin: 16px 0; font-size: 14.5px; } th, td { border: 1px solid var(--line); padding: 6px 10px; text-align: left; vertical-align: top; } th { font-weight: 700; }
  .group { margin-top: 28px; font-weight: 700; border-bottom:1px solid var(--line); padding-bottom:4px; }
  """;

 private static string Page(string company, Note n, Dictionary<int, string> images, List<string> tips, DateTime now) {
  var sb = new StringBuilder();
  sb.Append($"<!DOCTYPE html><html lang=\"tr\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\"><title>{H(n.Title)} · {H(company)}</title><style>{Css}</style></head><body><main>");
  sb.Append($"<a href=\"../index.html\">← {H(company)} sayfaları</a>");
  sb.Append($"<div class=\"muted\" style=\"margin-top:18px\">{H(n.Category?.Name)} › {H(company)}{(n.Subcategory is null ? "" : $" › {H(n.Subcategory.Name)}")}</div>");
  sb.Append($"<h1>{H(n.Title)}</h1><div class=\"muted\">Oluşturma: {n.CreatedAt.ToLocalTime():dd.MM.yyyy HH:mm} · Son düzenleme: {n.UpdatedAt.ToLocalTime():dd.MM.yyyy HH:mm}</div>");
  foreach (var seg in NoteBody.Parse(n.Body)) {
   switch (seg.Kind) {
    case NoteBody.Kind.Code: sb.Append($"<pre><code>{Runs(seg.Text)}</code></pre>"); break;
    case NoteBody.Kind.Image:
     if (images.TryGetValue(seg.ImageOrder, out var src))
      sb.Append($"<figure><img src=\"../{src}\" alt=\"Resim {seg.ImageOrder}\"{(seg.Width is { } w ? $" style=\"width:{w}%\"" : "")}></figure>");
     else sb.Append($"<p class=\"muted\">[resim {seg.ImageOrder} bulunamadı]</p>");
     break;
    case NoteBody.Kind.Table: {
     var (rows, header, widths) = NoteBody.TableRows(seg.Text);
     sb.Append(widths is null ? "<table>" : "<table style=\"width:100%;table-layout:fixed\"><colgroup>" +
      string.Concat(widths.Select(w => $"<col style=\"width:{w.ToString(System.Globalization.CultureInfo.InvariantCulture)}%\">")) + "</colgroup>");
     for (var i = 0; i < rows.Count; i++) {
      var tag = header && i == 0 ? "th" : "td";
      sb.Append("<tr>"); foreach (var c in rows[i]) sb.Append($"<{tag}>{Runs(c)}</{tag}>"); sb.Append("</tr>");
     }
     sb.Append("</table>"); break;
    }
    default: sb.Append($"<div class=\"text\">{Runs(seg.Text)}</div>"); break;
   }
  }
  // Gövdede yeri olmayan resimler de kaybolmasın.
  var placed = NoteBody.Parse(n.Body).Where(s => s.Kind == NoteBody.Kind.Image).Select(s => s.ImageOrder).ToHashSet();
  foreach (var (order, src) in images.Where(i => !placed.Contains(i.Key)).OrderBy(i => i.Key))
   sb.Append($"<figure><img src=\"../{src}\" alt=\"Resim {order}\"></figure>");
  if (!string.IsNullOrWhiteSpace(n.Code)) sb.Append($"<h2>ABAP Kod Örneği</h2><pre><code>{Runs(n.Code)}</code></pre>");
  if (tips.Count > 0) { sb.Append("<h2>İpuçları</h2><ul class=\"list\">"); foreach (var t in tips) sb.Append($"<li>{H(t)}</li>"); sb.Append("</ul>"); }
  var tags = n.TagNames.ToList(); var sources = n.SourceList;
  if (tags.Count > 0 || sources.Count > 0) {
   sb.Append("<div class=\"meta\">");
   if (tags.Count > 0) sb.Append($"<div>Etiketler: {H(string.Join(", ", tags))}</div>");
   foreach (var s in sources) {
    var text = NoteLinks.FormatSource(s);
    sb.Append(s.Source?.Url is { } url ? $"<div>Kaynak: <a href=\"{H(url)}\">{H(text)}</a></div>" : $"<div>Kaynak: {H(text)}</div>");
   }
   sb.Append("</div>");
  }
  sb.Append($"<p class=\"muted\" style=\"margin-top:40px\">ABAP Bilgi Bankası'ndan dışa aktarıldı: {now:dd.MM.yyyy HH:mm}</p></main></body></html>");
  return sb.ToString();
 }

 private static string Index(string company, List<(Note Note, string File)> pages, DateTime now) {
  var sb = new StringBuilder();
  sb.Append($"<!DOCTYPE html><html lang=\"tr\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\"><title>{H(company)} sayfaları</title><style>{Css}</style></head><body><main>");
  sb.Append($"<div class=\"muted\">Projeler</div><h1>{H(company)}</h1><div class=\"muted\">{pages.Count} sayfa · dışa aktarma: {now:dd.MM.yyyy HH:mm}</div>");
  // Alt kategorisi olanlar kendi başlıkları altında, olmayanlar "Genel"de (uygulamadaki sırayla).
  foreach (var g in pages.GroupBy(p => p.Note.Subcategory?.Name).OrderBy(g => g.Key is null ? 0 : 1).ThenBy(g => g.Min(p => p.Note.Subcategory?.SortOrder ?? 0))) {
   if (pages.Any(p => p.Note.Subcategory is not null)) sb.Append($"<div class=\"group\">{H(g.Key ?? Subcategory.General)}</div>");
   sb.Append("<ul class=\"list\">");
   foreach (var (n, file) in g) sb.Append($"<li><a href=\"{file}\">{H(n.Title)}</a> <span class=\"muted\">{n.UpdatedAt.ToLocalTime():dd.MM.yyyy}</span></li>");
   sb.Append("</ul>");
  }
  sb.Append("<p class=\"muted\" style=\"margin-top:40px\">Ham veri: notlar.json (metin, kod, etiket, kaynak, ipucu ve resim dosyaları).</p></main></body></html>");
  return sb.ToString();
 }
}
