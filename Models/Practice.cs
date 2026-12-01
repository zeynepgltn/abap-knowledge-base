using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace ABAPKnowledgeBase.Models;

// Kod pratiğinde bir problemin durumu (problemler Services/PracticeBank.cs'te, burada sadece ilerleme tutulur).
// Problem başına tek satır: yazılan son kod, durum, deneme sayısı.
public class PracticeProgress {
 [Key, DatabaseGenerated(DatabaseGeneratedOption.None)] public int ProblemNo {get;set;}
 // Editördeki son kod (taslak da olsa, gönderilmiş de olsa).
 public string Code {get;set;}="";
 public int Status {get;set;}=PracticeStatus.Draft;
 // Kullanıcının kendi verdiği puan: problemin yüzde kaçını çözdü (0–100). Null: henüz puanlanmadı.
 public int? Percent {get;set;}
 // Kaç kez "Gönder"e basıldı.
 public int Attempts {get;set;}
 public DateTime UpdatedAt {get;set;}=DateTime.UtcNow;
 public DateTime? SubmittedAt {get;set;}
 public DateTime? SolvedAt {get;set;}
}

public static class PracticeStatus {
 // Taslak: yazılıyor. Gönderildi: kontrol listesi ve örnek çözüm açık, kullanıcı henüz puanlamadı.
 // Çözüldü: %100. Kısmen: %100'ün altı (0 dahil).
 public const int Draft = 0, Submitted = 1, Solved = 2, Partial = 3;
}
