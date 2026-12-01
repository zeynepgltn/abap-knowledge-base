using ABAPKnowledgeBase.Data;
using ABAPKnowledgeBase.Models;
using Microsoft.EntityFrameworkCore;
namespace ABAPKnowledgeBase.Services;

/// <summary>
/// Formdaki etiket ve kaynak metnini Tags/NoteTags/Sources tablolarına bağlar.
/// Var olan etiket/kaynak yeniden kullanılır, yoksa oluşturulur. Toplu içe aktarmada aynı örnek
/// kullanılırsa aynı etiket iki kez eklenmez (henüz kaydedilmemiş olanlar da bellekte tutulur).
/// </summary>
public sealed class NoteLinks {
 private readonly NotesDbContext db;
 private readonly Dictionary<string, Tag> tags;
 private readonly Dictionary<string, Source> sources;

 private NoteLinks(NotesDbContext db, Dictionary<string, Tag> tags, Dictionary<string, Source> sources) {
  this.db = db; this.tags = tags; this.sources = sources;
 }

 // Veritabanının benzersiz indeksi büyük/küçük harfe duyarlı: "ALV" ve "alv" ikisi birden varsa ilki kullanılır.
 public static async Task<NoteLinks> LoadAsync(NotesDbContext db) => new(db,
  (await db.Tags.OrderBy(t => t.Id).ToListAsync()).DistinctBy(t => t.Name, StringComparer.OrdinalIgnoreCase)
   .ToDictionary(t => t.Name, StringComparer.OrdinalIgnoreCase),
  (await db.Sources.OrderBy(s => s.Id).ToListAsync()).DistinctBy(Key, StringComparer.OrdinalIgnoreCase)
   .ToDictionary(Key, StringComparer.OrdinalIgnoreCase));

 private static string Key(Source s) => $"{s.Kind}|{s.Name}|{s.Section}";

 // "a, b ,a" -> ["a", "b"]; boş ve tekrar eden adlar atılır, 100 karakterle sınırlanır.
 public static List<string> ParseTags(string? text) =>
  (text ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
   .Select(t => t.Length > 100 ? t[..100] : t).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

 // "OneNote: defter › bölüm" OneNote kaynağıdır; http(s):// veya www. ile başlayan adres web sitesidir;
 // geri kalan her metin dosya adı sayılır.
 public static Source? ParseSource(string? text) {
  text = text?.Trim();
  if (string.IsNullOrEmpty(text)) return null;
  const string prefix = "OneNote: ";
  var sep = text.IndexOf(" › ", StringComparison.Ordinal);
  if (text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && sep > prefix.Length)
   return new Source { Kind = Source.OneNote, Name = Cut(text[prefix.Length..sep], 200), Section = Cut(text[(sep + 3)..], 300) };
  if (Source.WebUrl(text) is not null) return new Source { Kind = Source.Web, Name = Cut(text, 1000) };
  return new Source { Kind = Source.File, Name = Cut(text, 200) };
 }
 private static string Cut(string s, int max) => (s.Length > max ? s[..max] : s).Trim();

 public Source? SourceFor(string? text) {
  var parsed = ParseSource(text);
  if (parsed is null) return null;
  if (sources.TryGetValue(Key(parsed), out var existing)) return existing;
  db.Sources.Add(parsed);
  return sources[Key(parsed)] = parsed;
 }

 // Kaynak kutusu: her satır bir kaynak. Satır sonundaki "| 42" (veya "| s. 42", "| sayfa 42") sayfa numarasıdır.
 // Boş satırlar atılır; en fazla 20 kaynak.
 public static List<(string Text, int? Page)> ParseSourceLines(string? text) {
  var result = new List<(string, int?)>();
  foreach (var raw in (text ?? "").Split('\n')) {
   var line = raw.Trim();
   if (line.Length == 0) continue;
   int? page = null;
   var m = PageSuffix.Match(line);
   if (m.Success && int.TryParse(m.Groups[2].Value, out var p)) { page = p; line = m.Groups[1].Value.Trim(); }
   if (line.Length == 0) continue;
   result.Add((line, page));
   if (result.Count == 20) break;
  }
  return result;
 }
 private static readonly System.Text.RegularExpressions.Regex PageSuffix =
  new(@"^(.*?)\s*\|\s*(?:s\.|sayfa|syf\.?|p\.)?\s*(\d{1,6})\s*$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

 // Bir kaynağın kutudaki satırı: "dosya.pdf | 42".
 public static string FormatSource(NoteSource s) => s.Page is { } p ? $"{s.Source} | {p}" : $"{s.Source}";

 // Notun kaynaklarını kutudaki satırlarla değiştirir. Var olan bağlantılar sırayla yeniden kullanılır, fazlası silinir.
 public void SetSources(Note note, string? text) {
  var wanted = ParseSourceLines(text).Select(l => (Source: SourceFor(l.Text), l.Page)).Where(l => l.Source is not null).ToList();
  var current = note.NoteSources.OrderBy(s => s.Order).ToList();
  for (var i = 0; i < wanted.Count; i++) {
   var link = i < current.Count ? current[i] : null;
   if (link is null) note.NoteSources.Add(link = new NoteSource { Note = note });
   link.Source = wanted[i].Source; link.Page = wanted[i].Page; link.Order = i + 1;
  }
  foreach (var extra in current.Skip(wanted.Count)) note.NoteSources.Remove(extra);
 }

 // Notun etiketlerini metindekilerle değiştirir; kaldırılan bağlantılar silinir, yeni etiketler eklenir.
 public void SetTags(Note note, string? text) {
  var wanted = ParseTags(text);
  foreach (var link in note.NoteTags.Where(l => l.Tag is null || !wanted.Contains(l.Tag.Name, StringComparer.OrdinalIgnoreCase)).ToList())
   note.NoteTags.Remove(link);
  foreach (var name in wanted.Where(n => !note.NoteTags.Any(l => string.Equals(l.Tag?.Name, n, StringComparison.OrdinalIgnoreCase)))) {
   if (!tags.TryGetValue(name, out var tag)) { tag = new Tag { Name = name }; db.Tags.Add(tag); tags[name] = tag; }
   note.NoteTags.Add(new NoteTag { Note = note, Tag = tag });
  }
 }

 public void Apply(Note note, string? tagsText, string? sourceText) {
  SetTags(note, tagsText);
  SetSources(note, sourceText);
 }

 // Düzenleme formu için notun etiket/kaynak metnini doldurur (NoteTags.Tag ve NoteSources.Source yüklü olmalı).
 public static void FillText(Note note) {
  note.TagsText = string.Join(", ", note.TagNames);
  note.SourceText = string.Join("\n", note.SourceList.Select(FormatSource));
 }

 // Hiçbir notta kullanılmayan etiket ve kaynakları temizler.
 public static async Task RemoveOrphansAsync(NotesDbContext db) {
  await db.Tags.Where(t => !t.NoteTags.Any()).ExecuteDeleteAsync();
  await db.Sources.Where(s => !s.NoteSources.Any()).ExecuteDeleteAsync();
 }
}
