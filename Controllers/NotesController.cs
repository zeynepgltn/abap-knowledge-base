using ABAPKnowledgeBase.Data;
using ABAPKnowledgeBase.Models;
using ABAPKnowledgeBase.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
namespace ABAPKnowledgeBase.Controllers;
public class NotesController(NotesDbContext db) : Controller {
 // edit=true: seçili not sağ panelde düzenleme formuyla açılır.
 // company: Projeler kategorisinde sadece o firmanın sayfaları listelenir.
 // tag: arama sonuçlarını bir etikete (OneNote bölümüne) daraltır.
 // create=true: sağ panelde, açık kategori/firma seçili yeni not formu açılır (ayrı sayfaya gitmeden).
 public async Task<IActionResult> Index(string? q, int? category, int? note, int? company, string? tag, bool edit = false, bool create = false) {
  ViewBag.Edit = edit && !create;
  ViewBag.Create = create;
  ViewBag.SelectedTag = tag;
  if (edit || create) await LoadCategories();
  // category=0 "kategori yok" demektir; filtre ve görünüm aynı değeri kullansın.
  if (category is <= 0) category = null;
  ViewBag.SelectedNote = note;
  ViewBag.Query = q;
  ViewBag.SelectedCategory = category;
  // Count notes in every category, including empty categories.
  var categories = await db.Categories.OrderBy(c => c.Id)
   .Select(c => new CategoryOverview { Id = c.Id, Name = c.Name, NoteCount = c.Notes.Count })
   .ToListAsync();
  ViewBag.CategoryOverviews = categories;
  // Komut alanı: işlem kodu (ZALV, ZQUIZ, /nZYENI...) yazıldıysa o ekrana gidilir, değilse arama yapılır.
  if (!string.IsNullOrWhiteSpace(q) && category is null) {
   if (TCodes.Resolve(q, categories.Select(c => (c.Id, c.Name))) is { } target) {
    TempData["Flash"] = target.Message;
    return LocalRedirect(target.Url);
   }
   if (TCodes.LooksLikeCode(q)) { TempData["Flash"] = $"{q.Trim().ToUpperInvariant()} işlem kodu yok; notlarda arandı."; TempData["FlashType"] = "W"; }
  }
  ViewBag.TotalNotes = categories.Sum(c => c.NoteCount);
  ViewBag.CategoryName = categories.FirstOrDefault(c => c.Id == category)?.Name;
  // Var olmayan kategori Id'si boş bir "Arama sonuçları" sayfası yerine 404 verir.
  if (category.HasValue && ViewBag.CategoryName is null) return NotFound();
  var projectsId = categories.FirstOrDefault(c => c.Name == CategorySeed.Projects)?.Id;
  ViewBag.ProjectsCategoryId = projectsId;
  // Firma adları Türkçe alfabe sırasıyla (Ç, Ş, Ü... doğru yerde) bellekte sıralanır; SQLite ikili sıralar.
  ViewBag.Companies = (await db.Companies
   .Select(c => new CategoryOverview { Id = c.Id, Name = c.Name, NoteCount = c.Notes.Count }).ToListAsync())
   .OrderBy(c => c.Name, TurkishOrder).ToList();
  // Firma sadece Projeler kategorisinde anlamlıdır.
  if (category != projectsId) company = null;
  // Projeler: sayfa listesinde bütün firmalar açılır-kapanır gruplar olarak durur, sayfaları altlarında (firma = aktif firma,
  // ayarları ve yeni not için). Bir nota doğrudan gelindiyse (firma verilmeden) o notun firması aktif olur.
  bool pickCompany = false;
  bool companyGroups = category.HasValue && category == projectsId && string.IsNullOrWhiteSpace(q);
  ViewBag.CompanyGroups = companyGroups;
  if (companyGroups && company is null && note.HasValue)
   company = await db.Notes.Where(n => n.Id == note.Value && n.CategoryId == category!.Value).Select(n => n.CompanyId).FirstOrDefaultAsync();
  ViewBag.PickCompany = pickCompany;
  ViewBag.SelectedCompany = company;
  ViewBag.CompanyName = company is null ? null : (ViewBag.Companies as List<CategoryOverview>)!.FirstOrDefault(c => c.Id == company)?.Name;
  if (company.HasValue && ViewBag.CompanyName is null) return NotFound();
  var notes = db.Notes.Include(n => n.Category).Include(n => n.Company).Include(n => n.NoteSources).ThenInclude(s => s.Source).Include(n => n.Subcategory)
   .Include(n => n.NoteTags).ThenInclude(t => t.Tag).AsSplitQuery().AsQueryable();
  if (company.HasValue && !companyGroups) notes = notes.Where(n => n.CompanyId == company.Value);
  if (!string.IsNullOrWhiteSpace(q)) return View(await Search(notes, q, category, tag));
  if (!category.HasValue || pickCompany) return View(new List<Note>());
  // Kategori listesi elle verilen sırada gösterilir ve sürüklenerek sıralanabilir.
  ViewBag.CanReorder = true;
  // Alt kategoriler: sayfa listesi bunlara göre gruplanır (boş olanlar da bırakma hedefi olarak görünür).
  // Projeler'de gruplar firmalardır; alt kategori gruplaması kullanılmaz.
  ViewBag.Subcategories = companyGroups ? new List<Subcategory>() : await db.Subcategories.Where(s => s.CategoryId == category.Value)
   .OrderBy(s => s.SortOrder).ThenBy(s => s.Id).ToListAsync();
  notes = notes.Where(n => n.CategoryId == category.Value).OrderBy(n => n.SortOrder).ThenBy(n => n.Id);
  return View(await notes.Take(1000).ToListAsync());
 }

 // Arama: aday notları veritabanı bulur (her kelime başlık, metin, kod, etiket veya resimdeki yazıda geçmeli),
 // NoteSearch puanlayıp pasaj çıkarır. Kategori/etiket sayıları filtre uygulanmadan önce hesaplanır ki
 // sonuçlar daraltıldığında diğer seçenekler de görünsün.
 private async Task<List<Note>> Search(IQueryable<Note> notes, string q, int? category, string? tag) {
  var term = q.Trim();
  // Sadece joker ("*", "+") yazıldıysa her şey eşleşirdi; harf içeren kelime yoksa sonuç yok.
  if (NoteSearch.Words(term).Length == 0) { ViewBag.ResultTotal = ViewBag.ResultCount = 0; ViewBag.CategoryFacets = new List<CategoryOverview>(); ViewBag.TagFacets = new List<(string Tag, int Count)>(); ViewBag.SearchHits = new Dictionary<int, NoteSearch.Hit>(); return []; }
  foreach (var word in NoteSearch.Words(term)) {
   var w = word;
   // TextMatch.Contains: büyük/küçük harf ve İ/ı farkı gözetmez (SQLite'ta tr_contains).
   notes = notes.Where(n => TextMatch.Contains(n.Title, w) || TextMatch.Contains(n.Body, w) ||
       TextMatch.Contains(n.Code, w) || n.NoteTags.Any(t => TextMatch.Contains(t.Tag!.Name, w)) ||
       n.Images.Any(i => TextMatch.Contains(i.OcrText, w)));
  }
  var candidates = await notes.Take(1000).ToListAsync();
  var ids = candidates.Select(n => n.Id).ToList();
  var ocr = (await db.NoteImages.Where(i => ids.Contains(i.NoteId) && i.OcrText != null)
    .Select(i => new { i.NoteId, i.OcrText }).ToListAsync())
   .GroupBy(i => i.NoteId).ToDictionary(g => g.Key, g => string.Join(" ", g.Select(i => i.OcrText)));
  var hits = NoteSearch.Rank(candidates, term, ocr);

  ViewBag.ResultTotal = hits.Count;
  ViewBag.CategoryFacets = hits.GroupBy(h => h.Note.Category!)
   .Select(g => new CategoryOverview { Id = g.Key.Id, Name = g.Key.Name, NoteCount = g.Count() })
   .OrderByDescending(f => f.NoteCount).ToList();
  if (category.HasValue) hits = hits.Where(h => h.Note.CategoryId == category.Value).ToList();
  ViewBag.TagFacets = hits.SelectMany(h => NoteSearch.TagsOf(h.Note)).GroupBy(t => t, StringComparer.OrdinalIgnoreCase)
   .Select(g => (Tag: g.Key, Count: g.Count())).OrderByDescending(t => t.Count).ThenBy(t => t.Tag).Take(15).ToList();
  if (!string.IsNullOrWhiteSpace(tag))
   hits = hits.Where(h => NoteSearch.TagsOf(h.Note).Contains(tag, StringComparer.OrdinalIgnoreCase)).ToList();

  ViewBag.ResultCount = hits.Count;
  ViewBag.SearchHits = hits.Take(200).ToDictionary(h => h.Note.Id);
  return hits.Take(200).Select(h => h.Note).ToList();
 }
 public async Task<IActionResult> Details(int id) {
  var note=await db.Notes.Include(n=>n.Category).Include(n=>n.Subcategory).Include(n=>n.Company).Include(n=>n.NoteSources).ThenInclude(s=>s.Source).Include(n=>n.NoteTags).ThenInclude(t=>t.Tag).FirstOrDefaultAsync(n=>n.Id==id);
  return note is null?NotFound():View(note);
 }
 // Not gövdesindeki "[resim:N]" satırlarının gösterdiği resim.
 [ResponseCache(Duration = 86400)]
 public async Task<IActionResult> Image(int noteId, int order) {
  var image = await db.NoteImages.AsNoTracking().FirstOrDefaultAsync(i => i.NoteId == noteId && i.Order == order);
  return image is null ? NotFound() : File(image.Data, image.ContentType);
 }
 // category/company verilirse form o kategori ve firma seçili açılır (ör. bir firmanın sayfalarındayken "+ Yeni Not").
 public async Task<IActionResult> Create(int? category, int? company) {
  await LoadCategories();
  return View(new Note { CategoryId = category ?? 0, CompanyId = company });
 }
 [HttpPost][ValidateAntiForgeryToken][RequestSizeLimit(MaxUploadBytes)][RequestFormLimits(MultipartBodyLengthLimit = MaxUploadBytes)]
 // Sadece formdaki alanlar bağlanır: Id, CreatedAt gibi alanlar dışarıdan gönderilse bile yok sayılır.
 // inline=true: form okuma ekranının sağ panelinden geldi; kayıttan sonra yeni not kendi listesinde seçili açılır.
 public async Task<IActionResult> Create([Bind(nameof(Note.Title), nameof(Note.Body), nameof(Note.Code), nameof(Note.TagsText),
   nameof(Note.CategoryId), nameof(Note.SubcategoryId), nameof(Note.CompanyId), nameof(Note.SourceText))] Note note,
   List<IFormFile>? newImages, bool inline=false, string? returnQ=null) {
  if (!await db.Categories.AnyAsync(c=>c.Id==note.CategoryId)) ModelState.AddModelError(nameof(note.CategoryId),"Kategori seçmelisin");
  await CheckCompany(note);
  await CheckSubcategory(note);
  var images = await ReadImagesAsync(newImages);
  CheckContent(note, images);
  if (!ModelState.IsValid) {
   await LoadCategories();
   if (inline) { ViewBag.Inline = true; ViewBag.CancelUrl = Url.Action(nameof(Index), new { category = note.CategoryId > 0 ? note.CategoryId : (int?)null, company = note.CompanyId, q = returnQ }); }
   return View(note);
  }
  note.CreatedAt=note.UpdatedAt=DateTime.UtcNow;
  note.SortOrder=await NextSortOrder(note.CategoryId);
  note.Body = AttachImages(note.Body, images, note.Images, firstOrder: 1);
  (await NoteLinks.LoadAsync(db)).Apply(note,note.TagsText,note.SourceText);
  db.Notes.Add(note);await db.SaveChangesAsync();
  if (inline) {
   TempData["Flash"] = $"\"{note.Title}\" eklendi.";
   return RedirectToAction(nameof(Index), new { category = note.CategoryId, company = note.CompanyId, note = note.Id });
  }
  return RedirectToAction(nameof(Details),new{id=note.Id});
 }

 // ---------- Resimler ----------
 // Formdan gelen resimler: dosya seç, açıklama kutusuna yapıştır (Ctrl+V) veya sürükle-bırak (site.js).
 // Tarayıcı her resme "yeni-<no>.<uzantı>" adını verir ve metne "[yeni-resim:<no>]" satırı koyar;
 // kayıtta bu satır "[resim:<sıra>]" olur. Metinde yeri olmayan resim notun sonuna eklenir.
 private const int MaxUploadBytes = 60 * 1024 * 1024, MaxImageBytes = 10 * 1024 * 1024;
 private static readonly HashSet<string> ImageTypes = ["image/png", "image/jpeg", "image/gif", "image/webp", "image/bmp"];
 private sealed record UploadedImage(string? Token, string ContentType, byte[] Data);

 private async Task<List<UploadedImage>> ReadImagesAsync(List<IFormFile>? files) {
  var result = new List<UploadedImage>();
  foreach (var file in files ?? []) {
   if (file.Length == 0) continue;
   if (!ImageTypes.Contains(file.ContentType)) { ModelState.AddModelError("newImages", $"{file.FileName}: sadece PNG, JPEG, GIF, WEBP veya BMP resim eklenebilir."); continue; }
   if (file.Length > MaxImageBytes) { ModelState.AddModelError("newImages", $"{file.FileName}: resim 10 MB'tan büyük olamaz."); continue; }
   using var ms = new MemoryStream();
   await file.CopyToAsync(ms);
   var token = System.Text.RegularExpressions.Regex.Match(file.FileName, @"^yeni-(\d+)\.");
   result.Add(new UploadedImage(token.Success ? token.Groups[1].Value : null, file.ContentType, ms.ToArray()));
  }
  // Resim yüklenemezse form yeniden açılır; seçilen resimler tarayıcıda kaybolur, metindeki yer tutucular temizlenir.
  return result;
 }

 // Açıklama ve kod tek başına boş bırakılabilir ama not tamamen boş olamaz.
 private void CheckContent(Note note, List<UploadedImage> images) {
  if (string.IsNullOrWhiteSpace(note.Body) && string.IsNullOrWhiteSpace(note.Code) && images.Count == 0)
   ModelState.AddModelError(nameof(note.Body), "Not boş olamaz: açıklama, ABAP kodu veya resimden en az birini ekle.");
 }

 // Yeni resimleri nota ekler ve metindeki yer tutucuları gerçek resim satırlarına çevirir.
 private static string AttachImages(string body, List<UploadedImage> images, ICollection<NoteImage> target, int firstOrder) {
  var order = firstOrder;
  foreach (var img in images) {
   target.Add(new NoteImage { Order = order, ContentType = img.ContentType, Data = img.Data });
   var placeholder = img.Token is null ? null : $"[yeni-resim:{img.Token}]";
   if (placeholder is not null && body.Contains(placeholder)) body = body.Replace(placeholder, $"[resim:{order}]");
   else body = body.TrimEnd() is { Length: > 0 } text ? text + $"\n[resim:{order}]" : $"[resim:{order}]";
   order++;
  }
  // Dosyası gelmeyen (ör. formdan kaldırılan) yer tutucular metinde kalmasın.
  return System.Text.RegularExpressions.Regex.Replace(body, @"^[ \t]*\[yeni-resim:\d+\][ \t]*\r?\n?", "", System.Text.RegularExpressions.RegexOptions.Multiline);
 }
 public async Task<IActionResult> Edit(int id) {
  var note=await LoadForEdit(id); if(note is null)return NotFound();
  NoteLinks.FillText(note); await LoadCategories(); return View(note);
 }
 private Task<Note?> LoadForEdit(int id) => db.Notes.Include(n=>n.NoteSources).ThenInclude(s=>s.Source).Include(n=>n.NoteTags).ThenInclude(t=>t.Tag).AsSplitQuery().FirstOrDefaultAsync(n=>n.Id==id);
 [HttpPost][ValidateAntiForgeryToken][RequestSizeLimit(MaxUploadBytes)][RequestFormLimits(MultipartBodyLengthLimit = MaxUploadBytes)]
 // inline=true: form okuma ekranının sağ panelinden geldi; kayıttan sonra aynı listeye ve nota dönülür.
 // newImages: eklenen resimler, deleteImages: silinmesi işaretlenen resimlerin sıra numaraları.
 public async Task<IActionResult> Edit(int id,Note input,List<IFormFile>? newImages,int[]? deleteImages,bool inline=false,int? returnCategory=null,string? returnQ=null,int? returnCompany=null) {
  if(id!=input.Id)return BadRequest();
  if(!await db.Categories.AnyAsync(c=>c.Id==input.CategoryId))ModelState.AddModelError(nameof(input.CategoryId),"Kategori seçmelisin");
  await CheckCompany(input);
  await CheckSubcategory(input);
  var images = await ReadImagesAsync(newImages);
  CheckContent(input, images);
  if(!ModelState.IsValid){
   await LoadCategories();
   // Hata olursa tam sayfa düzenleme gösterilir ama dönüş adresi korunur.
   if(inline){ViewBag.Inline=true;ViewBag.ReturnCategory=returnCategory;ViewBag.ReturnQ=returnQ;ViewBag.ReturnCompany=returnCompany;
    ViewBag.CancelUrl=Url.Action(nameof(Index),new{category=returnCategory,q=returnQ,company=returnCompany,note=id});}
   return View(input);
  }
  var note=await LoadForEdit(id);if(note is null)return NotFound();
  // Başka kategoriye taşınan not, yeni kategorisinin sonuna eklenir.
  var moved=note.CategoryId!=input.CategoryId;
  if(moved)note.SortOrder=await NextSortOrder(input.CategoryId);
  note.Title=input.Title;note.Body=input.Body;note.Code=input.Code;note.CategoryId=input.CategoryId;note.SubcategoryId=input.SubcategoryId;note.CompanyId=input.CompanyId;
  note.UpdatedAt=DateTime.UtcNow;
  // Silinen resimlerin satırları metinden de çıkarılır. Yeni resimler en büyük sıranın devamına eklenir
  // (silinen sıra numarası tekrar kullanılmaz; tarayıcı önbelleği eski resmi göstermesin).
  var removed = deleteImages?.Distinct().ToArray() ?? [];
  // Resim silme ve not kaydı birlikte yapılır: biri başarısız olursa hiçbiri uygulanmaz.
  await using var tx = await db.Database.BeginTransactionAsync();
  if (removed.Length > 0) {
   await db.NoteImages.Where(i => i.NoteId == id && removed.Contains(i.Order)).ExecuteDeleteAsync();
   foreach (var order in removed)
    note.Body = System.Text.RegularExpressions.Regex.Replace(note.Body, $@"^[ \t]*\[resim:{order}(?:\s+\d{{1,3}}\s*%)?\][ \t]*\r?\n?", "", System.Text.RegularExpressions.RegexOptions.Multiline);
  }
  var maxOrder = await db.NoteImages.Where(i => i.NoteId == id).MaxAsync(i => (int?)i.Order) ?? 0;
  if (removed.Length > 0) maxOrder = Math.Max(maxOrder, removed.Max());
  note.Body = AttachImages(note.Body, images, note.Images, maxOrder + 1);
  (await NoteLinks.LoadAsync(db)).Apply(note,input.TagsText,input.SourceText);
  await db.SaveChangesAsync();
  await tx.CommitAsync();
  await NoteLinks.RemoveOrphansAsync(db);
  if(inline){
   TempData["Flash"]=$"\"{note.Title}\" kaydedildi.";
   // Başka kategoriye taşınan not: ekran bulunduğu listede kalır (not yeni yerinde açılmaz).
   if(moved){
    TempData["Flash"]=$"\"{note.Title}\" \"{await db.Categories.Where(c=>c.Id==note.CategoryId).Select(c=>c.Name).FirstAsync()}\" kategorisine taşındı.";
    if(returnCategory is not null && returnCategory!=note.CategoryId)return RedirectToAction(nameof(Index),new{category=returnCategory,q=returnQ,company=returnCompany});
   }
   // Not başka bir firmaya/kategoriye taşındıysa listede kaybolmasın diye firma filtresi bırakılır.
   if(returnCompany is not null && returnCompany!=note.CompanyId)returnCompany=null;
   return RedirectToAction(nameof(Index),new{category=returnCategory,q=returnQ,company=returnCompany,note=id});
  }
  return RedirectToAction(nameof(Details),new{id});
 }
 // Silme sadece POST + anti-forgery ile yapılır; GET linkiyle (ör. tarayıcı ön yüklemesi) not silinemez.
 // q/category/company gelirse kullanıcı geldiği listeye döner; gelmezse silinen notun kategorisine döner.
 [HttpPost][ValidateAntiForgeryToken]
 public async Task<IActionResult> Delete(int id, string? q, int? category, int? company) {
  var note = await db.Notes.FindAsync(id);
  if (note is null) return NotFound();
  // Kategori listesinden silinince silinen notun altındaki (son notsa üstündeki) not açılır; liste aynı yerde kalır.
  int? neighbor = null;
  if (string.IsNullOrWhiteSpace(q) && category == note.CategoryId) {
   var same = db.Notes.Where(n => n.CategoryId == note.CategoryId && n.Id != id && (company == null || n.CompanyId == company));
   neighbor = await same.Where(n => n.SortOrder > note.SortOrder || (n.SortOrder == note.SortOrder && n.Id > id)).OrderBy(n => n.SortOrder).ThenBy(n => n.Id).Select(n => (int?)n.Id).FirstOrDefaultAsync()
    ?? await same.Where(n => n.SortOrder < note.SortOrder || (n.SortOrder == note.SortOrder && n.Id < id)).OrderByDescending(n => n.SortOrder).ThenByDescending(n => n.Id).Select(n => (int?)n.Id).FirstOrDefaultAsync();
  }
  db.Notes.Remove(note);
  await db.SaveChangesAsync();
  await NoteLinks.RemoveOrphansAsync(db);
  TempData["Flash"] = $"\"{note.Title}\" silindi.";
  if (category is null && string.IsNullOrWhiteSpace(q)) category = note.CategoryId;
  return RedirectToAction(nameof(Index), new { q, category, company, note = neighbor });
 }

 // Sayfa listesinde sürükle-bırak sonrası yeni sıra. ids: listedeki notlar yeni sıralarıyla.
 // Sadece bu notların mevcut sıra numaraları kendi aralarında yeniden dağıtılır; böylece firma
 // filtresiyle görülen alt liste sıralansa da kategorideki diğer notların yeri değişmez.
 [HttpPost][ValidateAntiForgeryToken]
 public async Task<IActionResult> Reorder([FromBody] int[]? ids) {
  if (ids is null || ids.Length == 0 || ids.Distinct().Count() != ids.Length) return BadRequest();
  var notes = await db.Notes.Where(n => ids.Contains(n.Id)).ToListAsync();
  if (notes.Count != ids.Length || notes.Select(n => n.CategoryId).Distinct().Count() != 1) return BadRequest();
  var slots = notes.Select(n => n.SortOrder).OrderBy(x => x).ToList();
  // Aynı sıra numarası olan notlar varsa (eski veriler) çakışmasın diye ardışık numara verilir.
  if (slots.Distinct().Count() != slots.Count) slots = Enumerable.Range(slots[0], slots.Count).ToList();
  var byId = notes.ToDictionary(n => n.Id);
  for (var i = 0; i < ids.Length; i++) byId[ids[i]].SortOrder = slots[i];
  await db.SaveChangesAsync();
  return NoContent();
 }

 // Sayfa listesinden sürüklenen not soldaki kategorilerden birine (Projeler'de bir firmaya) bırakılınca taşınır.
 // Not yeni kategorisinin sonuna eklenir; alt kategorisi "Genel" olur, firma sadece Projeler'de tutulur.
 public sealed record MoveToRequest(int Id, int CategoryId, int? CompanyId);
 [HttpPost][ValidateAntiForgeryToken]
 public async Task<IActionResult> MoveTo([FromBody] MoveToRequest r) {
  var note = await db.Notes.FirstOrDefaultAsync(n => n.Id == r.Id);
  var category = await db.Categories.Where(c => c.Id == r.CategoryId).Select(c => new { c.Id, c.Name }).FirstOrDefaultAsync();
  if (note is null || category is null) return NotFound();
  var projects = await ProjectsId();
  if (r.CompanyId is int cid && (category.Id != projects || !await db.Companies.AnyAsync(c => c.Id == cid))) return BadRequest();
  if (note.CategoryId == category.Id && note.CompanyId == r.CompanyId) return Json(new { moved = false, category = category.Name });
  if (note.CategoryId != category.Id) { note.SortOrder = await NextSortOrder(category.Id); note.SubcategoryId = null; }
  note.CategoryId = category.Id;
  note.CompanyId = category.Id == projects ? r.CompanyId : null;
  note.UpdatedAt = DateTime.UtcNow;
  await db.SaveChangesAsync();
  var company = note.CompanyId is int id ? await db.Companies.Where(c => c.Id == id).Select(c => c.Name).FirstAsync() : null;
  return Json(new { moved = true, category = company is null ? category.Name : $"{category.Name} › {company}" });
 }

 // ---------- Firmalar (Projeler kategorisinin alt alanı) ----------

 [HttpPost][ValidateAntiForgeryToken]
 public async Task<IActionResult> CreateCompany(string? name) {
  name = name?.Trim();
  if (string.IsNullOrEmpty(name) || name.Length > 100) { TempData["Flash"] = "Firma adı 1-100 karakter olmalı."; TempData["FlashType"] = "W"; }
  else if (await db.Companies.AnyAsync(c => c.Name == name)) { TempData["Flash"] = $"\"{name}\" adında bir firma zaten var."; TempData["FlashType"] = "W"; }
  else {
   var company = new Company { Name = name };
   db.Companies.Add(company); await db.SaveChangesAsync();
   TempData["Flash"] = $"\"{name}\" firması eklendi.";
   return RedirectToAction(nameof(Index), new { category = await ProjectsId(), company = company.Id });
  }
  return RedirectToAction(nameof(Index), new { category = await ProjectsId() });
 }
 [HttpPost][ValidateAntiForgeryToken]
 public async Task<IActionResult> RenameCompany(int id, string? name) {
  var company = await db.Companies.FindAsync(id);
  if (company is null) return NotFound();
  name = name?.Trim();
  if (string.IsNullOrEmpty(name) || name.Length > 100) { TempData["Flash"] = "Firma adı 1-100 karakter olmalı."; TempData["FlashType"] = "W"; }
  else if (await db.Companies.AnyAsync(c => c.Name == name && c.Id != id)) { TempData["Flash"] = $"\"{name}\" adında bir firma zaten var."; TempData["FlashType"] = "W"; }
  else { company.Name = name; await db.SaveChangesAsync(); TempData["Flash"] = $"Firma adı \"{name}\" olarak değiştirildi."; }
  return RedirectToAction(nameof(Index), new { category = await ProjectsId(), company = id });
 }
 // Sayfası olan firma silinmez; önce sayfaları silinmeli ya da başka firmaya taşınmalı.
 [HttpPost][ValidateAntiForgeryToken]
 public async Task<IActionResult> DeleteCompany(int id) {
  var company = await db.Companies.FindAsync(id);
  if (company is null) return NotFound();
  if (await db.Notes.AnyAsync(n => n.CompanyId == id)) {
   TempData["Flash"] = $"\"{company.Name}\" firmasında hâlâ sayfa var; önce sayfaları sil veya başka firmaya taşı."; TempData["FlashType"] = "W";
   return RedirectToAction(nameof(Index), new { category = await ProjectsId(), company = id });
  }
  db.Companies.Remove(company); await db.SaveChangesAsync();
  TempData["Flash"] = $"\"{company.Name}\" firması silindi.";
  return RedirectToAction(nameof(Index), new { category = await ProjectsId() });
 }

 // Not formundaki kategori önerisi (site.js): başlık, açıklama ve koda göre en uygun kategori; öneri yoksa 204.
 // Veri değiştirmez, sadece okur.
 public sealed record SuggestRequest(string? Title, string? Body, string? Code);
 [HttpPost("/Notes/SuggestCategory")][IgnoreAntiforgeryToken]
 public async Task<IActionResult> SuggestCategory([FromBody] SuggestRequest r, [FromServices] ICategorySuggester suggester) {
  var cats = (await db.Categories.AsNoTracking().OrderBy(c => c.Id).Select(c => new { c.Id, c.Name }).ToListAsync()).Select(c => (c.Id, c.Name)).ToList();
  var s = suggester.Suggest(r.Title, r.Body, r.Code, cats);
  if (s is null) return NoContent();
  return Json(new { id = s.CategoryId, name = s.Name, code = TCodes.ForCategory(s.Name), confidence = s.Confidence, hits = s.Hits,
   alternatives = s.Alternatives.Select(x => new { id = x.Id, name = x.Name, code = TCodes.ForCategory(x.Name) }) });
 }
 // Üst çubuktaki ⇩ ZIP: hangi notların dışa aktarılacağı seçilir (tümü, kategori, alt kategori, firma).
 // category/company: açık olan liste önceden işaretli gelir.
 [HttpGet("/DisariAktar")]
 public async Task<IActionResult> Export(int? category, int? company) {
  var projects = await ProjectsId();
  var cats = await db.Categories.AsNoTracking().OrderBy(c => c.Id).Select(c => new { c.Id, c.Name }).ToListAsync();
  var byCat = await db.Notes.GroupBy(n => n.CategoryId).Select(g => new { g.Key, Count = g.Count(),
   General = g.Count(n => n.SubcategoryId == null), NoCompany = g.Count(n => n.CompanyId == null) }).ToDictionaryAsync(x => x.Key);
  var subs = await db.Subcategories.AsNoTracking().OrderBy(s => s.SortOrder).ThenBy(s => s.Id)
   .Select(s => new { s.Id, s.CategoryId, s.Name, Count = s.Notes.Count }).ToListAsync();
  var companies = await db.Companies.AsNoTracking().OrderBy(c => c.Name)
   .Select(c => new { c.Id, c.Name, Count = c.Notes.Count }).ToListAsync();
  var tree = cats.Select(c => {
   var counts = byCat.GetValueOrDefault(c.Id);
   var parts = new List<NoteExport.Part>();
   if (c.Id == projects) {
    parts.AddRange(companies.Select(co => new NoteExport.Part("co", co.Id, co.Name, co.Count, co.Id == company)));
    if (counts?.NoCompany > 0) parts.Add(new NoteExport.Part("noco", c.Id, "Firması olmayanlar", counts.NoCompany, false));
   } else {
    var own = subs.Where(s => s.CategoryId == c.Id).ToList();
    if (own.Count > 0) {
     if (counts?.General > 0) parts.Add(new NoteExport.Part("gen", c.Id, Subcategory.General, counts.General, false));
     parts.AddRange(own.Select(s => new NoteExport.Part("sub", s.Id, s.Name, s.Count, false)));
    }
   }
   return new NoteExport.Group(c.Id, c.Name, counts?.Count ?? 0, c.Id == category && company is null, parts);
  }).ToList();
  ViewBag.TotalNotes = tree.Sum(t => t.Count);
  return View(tree);
 }
 // Seçilen notların ZIP'i: all=true hepsi; cat/sub/gen/co/noco seçimin parçaları (NoteExport.Selection).
 [HttpGet("/DisariAktar/zip")]
 public async Task<IActionResult> ExportZip(bool all, int[]? cat, int[]? sub, int[]? gen, int[]? co, int[]? noco) {
  var export = await NoteExport.BuildAsync(db, new NoteExport.Selection(all, cat ?? [], sub ?? [], gen ?? [], co ?? [], noco ?? []));
  if (export is null) {
   TempData["Flash"] = "Dışa aktarılacak not yok: en az bir dolu bölüm seç."; TempData["FlashType"] = "W";
   return RedirectToAction(nameof(Export));
  }
  return File(export.Zip, "application/zip", export.FileName);
 }
 // Firmayı sayfalarıyla (resim, etiket bağı, kaynak bağı, ipucu dahil) siler. Yanlışlıkla silinmesin diye firma adı aynen yazılmalı.
 // Silinen veri sadece eski günlerin yedeklerinde kalır (son 14 gün); kalıcı kopya dışa aktarılan ZIP'tir.
 [HttpPost][ValidateAntiForgeryToken]
 public async Task<IActionResult> DeleteCompanyWithNotes(int id, string? confirmName) {
  var company = await db.Companies.FindAsync(id);
  if (company is null) return NotFound();
  if (!string.Equals(confirmName?.Trim(), company.Name, StringComparison.CurrentCulture)) {
   TempData["Flash"] = $"Silinmedi: onay için firma adını aynen \"{company.Name}\" yazmalısın."; TempData["FlashType"] = "W";
   return RedirectToAction(nameof(Index), new { category = await ProjectsId(), company = id });
  }
  await using var tx = await db.Database.BeginTransactionAsync();
  var count = await db.Notes.Where(n => n.CompanyId == id).ExecuteDeleteAsync();
  db.Companies.Remove(company);
  await db.SaveChangesAsync();
  await tx.CommitAsync();
  await NoteLinks.RemoveOrphansAsync(db);
  TempData["Flash"] = $"\"{company.Name}\" firması ve {count} sayfası silindi.";
  return RedirectToAction(nameof(Index), new { category = await ProjectsId() });
 }

 private async Task LoadCategories() {
  ViewBag.CategoryItems=new SelectList(await db.Categories.OrderBy(c=>c.Id).ToListAsync(),"Id","Name");
  ViewBag.CompanyItems=new SelectList((await db.Companies.ToListAsync()).OrderBy(c=>c.Name, TurkishOrder),"Id","Name");
  ViewBag.ProjectsCategoryId=await ProjectsId();
  ViewBag.SubcategoryItems=await db.Subcategories.OrderBy(s=>s.CategoryId).ThenBy(s=>s.SortOrder).ThenBy(s=>s.Id).ToListAsync();
 }
 private static readonly StringComparer TurkishOrder = StringComparer.Create(new System.Globalization.CultureInfo("tr-TR"), ignoreCase: true);
 private async Task<int> NextSortOrder(int categoryId) => (await db.Notes.Where(n => n.CategoryId == categoryId).MaxAsync(n => (int?)n.SortOrder) ?? 0) + 1;
 private async Task<int?> ProjectsId() => await db.Categories.Where(c => c.Name == CategorySeed.Projects).Select(c => (int?)c.Id).FirstOrDefaultAsync();
 // Firma sadece Projeler kategorisinde tutulur; başka kategoride gelen firma bilgisi atılır.
 private async Task CheckCompany(Note note) {
  if (note.CategoryId != await ProjectsId()) { note.CompanyId = null; return; }
  if (note.CompanyId is int id && !await db.Companies.AnyAsync(c => c.Id == id)) ModelState.AddModelError(nameof(note.CompanyId), "Firma bulunamadı");
 }
 // Alt kategori notun kendi kategorisine ait olmalı; kategori değişince eski alt kategori düşer (Genel).
 private async Task CheckSubcategory(Note note) {
  if (note.SubcategoryId is int id && !await db.Subcategories.AnyAsync(s => s.Id == id && s.CategoryId == note.CategoryId)) note.SubcategoryId = null;
 }
 // Fosforlu kalem: okuma ekranında seçilen metin vurgulanır (On=true) ya da vurgusu kaldırılır.
 // Segment/Start/End: metin parçasının sırası ve işaretsiz metindeki konumlar (_NoteBody data-seg / data-o).
 // Stamp: sayfadaki notun UpdatedAt'i; not bu arada başka yerde değiştiyse 409 döner, eski görünüm üzerine yazılmaz.
 // Stamp metin olarak gelir: tick sayısı JavaScript'in tam sayı sınırını (2^53) aşar, sayı olsa yuvarlanırdı.
 public sealed record MarkRequest(int Id, int Segment, int Start, int End, bool On, string? Stamp, string? Color = null);
 [HttpPost][ValidateAntiForgeryToken]
 public async Task<IActionResult> Mark([FromBody] MarkRequest r) {
  var note = await db.Notes.FirstOrDefaultAsync(n => n.Id == r.Id);
  if (note is null) return NotFound();
  if (note.UpdatedAt.Ticks.ToString() != r.Stamp) return Conflict();
  // Segment -1: notun ayrı "ABAP kodu" alanı; diğerleri gövdedeki metin/kod parçaları.
  if (r.Segment == -1) {
   if (NoteBody.SetMarkText(note.Code, r.Start, r.End, r.On, NoteBody.ColorOf(r.Color)) is not { } code) return BadRequest();
   note.Code = code;
  } else {
   if (NoteBody.SetMark(note.Body, r.Segment, r.Start, r.End, r.On, NoteBody.ColorOf(r.Color)) is not { } body) return BadRequest();
   note.Body = body;
  }
  note.UpdatedAt = DateTime.UtcNow;
  await db.SaveChangesAsync();
  return Json(new { stamp = note.UpdatedAt.Ticks.ToString() });
 }
 // Okuma ekranında resmin boyutu: Width = metin alanına göre yüzde (10-100; null/100 = resmin kendi boyu).
 // ---------- İpuçları ----------
 // Nota özel ipuçları (okuma/düzenleme ekranında notun sağındaki sütun, _Tips + site.js). Yazdıkça kaydedilir;
 // notun kendisine (UpdatedAt, vurgu damgası) dokunmaz.
 private const int MaxTipText = 2000;
 public sealed record TipRequest(int Id, int NoteId, string? Text);
 [HttpPost][ValidateAntiForgeryToken]
 public async Task<IActionResult> TipAdd([FromBody] TipRequest r) {
  if (!await db.Notes.AnyAsync(n => n.Id == r.NoteId)) return NotFound();
  var last = await db.NoteTips.Where(t => t.NoteId == r.NoteId).MaxAsync(t => (int?)t.SortOrder) ?? 0;
  var tip = new NoteTip { NoteId = r.NoteId, Text = ClipTip(r.Text), SortOrder = last + 1 };
  db.NoteTips.Add(tip);
  await db.SaveChangesAsync();
  return Json(new { id = tip.Id });
 }
 [HttpPost][ValidateAntiForgeryToken]
 public async Task<IActionResult> TipUpdate([FromBody] TipRequest r) {
  var tip = await db.NoteTips.FindAsync(r.Id);
  if (tip is null) return NotFound();
  tip.Text = ClipTip(r.Text);
  await db.SaveChangesAsync();
  return NoContent();
 }
 [HttpPost][ValidateAntiForgeryToken]
 public async Task<IActionResult> TipDelete([FromBody] TipRequest r) {
  await db.NoteTips.Where(t => t.Id == r.Id).ExecuteDeleteAsync();
  return NoContent();
 }
 private static string ClipTip(string? text) { var t = (text ?? "").Replace("\r\n", "\n").TrimEnd(); return t.Length > MaxTipText ? t[..MaxTipText] : t; }

 // Stamp: Mark'taki gibi; not bu arada değiştiyse 409 döner.
 public sealed record ImageSizeRequest(int Id, int Order, int? Width, string? Stamp);
 [HttpPost][ValidateAntiForgeryToken]
 public async Task<IActionResult> ImageSize([FromBody] ImageSizeRequest r) {
  var note = await db.Notes.FirstOrDefaultAsync(n => n.Id == r.Id);
  if (note is null) return NotFound();
  if (note.UpdatedAt.Ticks.ToString() != r.Stamp) return Conflict();
  if (NoteBody.SetImageWidth(note.Body, r.Order, r.Width) is not { } body) return BadRequest();
  note.Body = body;
  note.UpdatedAt = DateTime.UtcNow;
  await db.SaveChangesAsync();
  return Json(new { stamp = note.UpdatedAt.Ticks.ToString() });
 }
 public sealed class CategoryOverview { public int Id {get;set;} public string Name {get;set;}=""; public int NoteCount {get;set;} }
}
