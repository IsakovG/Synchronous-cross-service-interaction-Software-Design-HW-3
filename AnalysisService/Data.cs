using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace AnalysisService;

public class AnalysisReport
{
    [Key]
    public Guid Id { get; set; }
    public Guid WorkId { get; set; } // ID файла из Storage
    public string StudentName { get; set; } = string.Empty;
    public string AssignmentId { get; set; } = string.Empty;
    public bool IsPlagiarism { get; set; }
    public string PlagiarismDetails { get; set; } = string.Empty; // "Чисто" или "Списано у..."
    public string WordCloudUrl { get; set; } = string.Empty; // Ссылка на картинку
    public DateTime AnalyzedAt { get; set; }

    // Хеш контента для простой проверки плагиата
    public string ContentHash { get; set; } = string.Empty;
}

public class AnalysisContext : DbContext
{
    public AnalysisContext(DbContextOptions<AnalysisContext> options) : base(options) { }
    public DbSet<AnalysisReport> Reports { get; set; }
}