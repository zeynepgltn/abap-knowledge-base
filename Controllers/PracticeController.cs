using System.Text.RegularExpressions;
using ABAPKnowledgeBase.Data;
using ABAPKnowledgeBase.Models;
using ABAPKnowledgeBase.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace ABAPKnowledgeBase.Controllers;

// Status: problem no → PracticeStatus, Percent: puanlanan problem no → yüzde (hiç açılmamış problem listede yok).
public sealed record PracticeListPage(IReadOnlyDictionary<int, int> Status, IReadOnlyDictionary<int, int> Percent, string? Level, PracticeProblem? Next) {
 public int StatusOf(int no) => Status.TryGetValue(no, out var s) ? s : -1;
}
public sealed record CheckResult(string Label, bool Found);
public sealed record PracticePage(PracticeProblem Problem, PracticeProgress? Progress, List<CheckResult> Checks, PracticeProblem? Prev, PracticeProblem? NextProblem, int Solved, int Total);
public sealed record PracticeSaveRequest(int No, string? Code);

// Kod pratiği (HackerRank tarzı, ABAP): /Pratik listesi, /Pratik/{no} problem ekranı.
// Kod çalıştırılamadığı için: yaz → Gönder → kontrol listesi + örnek çözüm → yüzde kaçını çözdüğünü kendin gir (%100 = çözüldü).
[Route("Pratik")]
public class PracticeController(NotesDbContext db) : Controller {
 private const int MaxCode = 50_000;

 [HttpGet("")]
 public async Task<IActionResult> Index(string? level) {
  var saved = await db.PracticeProgress.AsNoTracking().Select(p => new { p.ProblemNo, p.Status, p.Percent }).ToListAsync();
  var progress = saved.ToDictionary(p => p.ProblemNo, p => p.Status);
  var percent = saved.Where(p => p.Percent != null).ToDictionary(p => p.ProblemNo, p => p.Percent!.Value);
  var next = PracticeBank.All.FirstOrDefault(p => !progress.TryGetValue(p.No, out var s) || s != PracticeStatus.Solved);
  return View(new PracticeListPage(progress, percent, level, next));
 }

 [HttpGet("{no:int}")]
 public async Task<IActionResult> Problem(int no) {
  var problem = PracticeBank.Find(no);
  if (problem is null) return NotFound();
  var progress = await db.PracticeProgress.AsNoTracking().FirstOrDefaultAsync(p => p.ProblemNo == no);
  // Kontrol listesi sadece gönderilmiş kod için gösterilir (çözüme bakmadan önce ipucu vermesin).
  var checks = progress is { Status: not PracticeStatus.Draft } ? Evaluate(problem, progress.Code) : [];
  var solved = await db.PracticeProgress.CountAsync(p => p.Status == PracticeStatus.Solved);
  var idx = Array.IndexOf(PracticeBank.All, problem);
  return View(new PracticePage(problem, progress, checks,
   idx > 0 ? PracticeBank.All[idx - 1] : null, idx < PracticeBank.All.Length - 1 ? PracticeBank.All[idx + 1] : null,
   solved, PracticeBank.All.Length));
 }

 // Editörden otomatik taslak kaydı (yazarken birkaç saniyede bir).
 [HttpPost("Kaydet"), ValidateAntiForgeryToken]
 public async Task<IActionResult> Save([FromBody] PracticeSaveRequest r) {
  if (PracticeBank.Find(r.No) is null) return NotFound();
  var p = await GetOrAdd(r.No);
  p.Code = Clip(r.Code);
  p.UpdatedAt = DateTime.UtcNow;
  await db.SaveChangesAsync();
  return NoContent();
 }

 // Gönder: kod kaydedilir, kontrol listesi ve örnek çözüm açılır.
 [HttpPost("Gonder"), ValidateAntiForgeryToken]
 public async Task<IActionResult> Submit(int no, string? code) {
  if (PracticeBank.Find(no) is null) return NotFound();
  var p = await GetOrAdd(no);
  p.Code = Clip(code);
  p.Attempts++;
  p.Status = PracticeStatus.Submitted;
  p.SubmittedAt = p.UpdatedAt = DateTime.UtcNow;
  await db.SaveChangesAsync();
  TempData["Flash"] = $"{no}. problem gönderildi: kontrol listesine ve örnek çözüme bakıp yüzde kaçını çözdüğünü gir.";
  return Redirect($"/Pratik/{no}#sonuc");
 }

 // Kullanıcının kendi değerlendirmesi: yüzde kaçını çözdü. %100 çözüldü sayılır ve sonraki probleme geçilir.
 [HttpPost("Isaretle"), ValidateAntiForgeryToken]
 public async Task<IActionResult> Mark(int no, int? percent) {
  var p = await db.PracticeProgress.FindAsync(no);
  if (p is null || PracticeBank.Find(no) is null) return NotFound();
  // Çözüm görülmeden (taslakken) ya da geçersiz değerle puan verilmez.
  if (p.Status == PracticeStatus.Draft || percent is not (>= 0 and <= 100)) return BadRequest();
  var solved = percent == 100;
  p.Percent = percent;
  p.Status = solved ? PracticeStatus.Solved : PracticeStatus.Partial;
  p.SolvedAt = solved ? DateTime.UtcNow : null;
  p.UpdatedAt = DateTime.UtcNow;
  await db.SaveChangesAsync();
  var next = PracticeBank.All.FirstOrDefault(x => x.No > no);
  TempData["Flash"] = solved ? $"{no}. problem: %100, çözüldü." : $"{no}. problem: %{percent} kaydedildi; istediğinde yeniden dene.";
  return Redirect(solved && next is not null ? $"/Pratik/{next.No}" : $"/Pratik/{no}#sonuc");
 }

 // Yeniden dene: kod kalır, çözüm ve kontrol listesi kapanır.
 [HttpPost("Yeniden"), ValidateAntiForgeryToken]
 public async Task<IActionResult> Retry(int no, bool clear = false) {
  var p = await db.PracticeProgress.FindAsync(no);
  if (p is null) return Redirect($"/Pratik/{no}");
  p.Status = PracticeStatus.Draft;
  if (clear) { p.Code = ""; p.Percent = null; p.SolvedAt = null; }
  p.UpdatedAt = DateTime.UtcNow;
  await db.SaveChangesAsync();
  return Redirect($"/Pratik/{no}");
 }

 private async Task<PracticeProgress> GetOrAdd(int no) {
  var p = await db.PracticeProgress.FindAsync(no);
  if (p is null) db.PracticeProgress.Add(p = new PracticeProgress { ProblemNo = no });
  return p;
 }

 private static string Clip(string? code) {
  var c = (code ?? "").Replace("\r\n", "\n").TrimEnd();
  return c.Length > MaxCode ? c[..MaxCode] : c;
 }

 // Yazılan kodda aranan parçalar. ABAP büyük/küçük harf duyarsız; " ile başlayan yorumlar ve * ile başlayan yorum satırları aranmaz.
 public static List<CheckResult> Evaluate(PracticeProblem problem, string code) {
  var lines = code.Split('\n').Where(l => !l.TrimStart().StartsWith('*')).Select(StripComment);
  var text = string.Join("\n", lines);
  return problem.Checks.Select(c => {
   bool found;
   try { found = Regex.IsMatch(text, c.Pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(200)); }
   catch (RegexMatchTimeoutException) { found = false; }
   return new CheckResult(c.Label, found);
  }).ToList();
 }

 // Satırdaki " yorumunu atar (tırnak ve ters tırnak içindeki " hariç).
 private static string StripComment(string line) {
  char? quote = null;
  for (var i = 0; i < line.Length; i++) {
   var ch = line[i];
   if (quote is not null) { if (ch == quote) quote = null; }
   else if (ch is '\'' or '`' or '|') quote = ch;
   else if (ch == '"') return line[..i];
  }
  return line;
 }
}
