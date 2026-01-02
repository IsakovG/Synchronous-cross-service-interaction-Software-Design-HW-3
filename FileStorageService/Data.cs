using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace FileStorageService;

// Модель метаданных файла
public class FileMetadata
{
    [Key]
    public Guid Id { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string AssignmentId { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty; // Путь на диске
    public DateTime UploadedAt { get; set; }
}

// Контекст БД
public class StorageContext : DbContext
{
    public StorageContext(DbContextOptions<StorageContext> options) : base(options) { }
    public DbSet<FileMetadata> Files { get; set; }
}