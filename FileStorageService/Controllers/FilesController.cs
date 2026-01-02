using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FileStorageService.Controllers;

[ApiController]
[Route("[controller]")]
public class FilesController : ControllerBase
{
    private readonly StorageContext _context;
    private readonly IWebHostEnvironment _env;

    public FilesController(StorageContext context, IWebHostEnvironment env)
    {
        _context = context;
        _env = env;
    }

    // Загрузка файла
    [HttpPost("upload")]
    public async Task<IActionResult> Upload([FromForm] IFormFile file, [FromForm] string studentName, [FromForm] string assignmentId)
    {
        if (file == null || file.Length == 0) return BadRequest("No file uploaded.");

        // Папка для хранения внутри контейнера
        var uploadPath = Path.Combine(_env.ContentRootPath, "uploads");
        Directory.CreateDirectory(uploadPath);

        var fileId = Guid.NewGuid();
        var fileName = $"{fileId}_{file.FileName}";
        var fullPath = Path.Combine(uploadPath, fileName);

        // Сохраняем файл физически
        using (var stream = new FileStream(fullPath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        // Сохраняем метаданные в БД
        var metadata = new FileMetadata
        {
            Id = fileId,
            StudentName = studentName,
            AssignmentId = assignmentId,
            FileName = file.FileName,
            FilePath = fullPath,
            UploadedAt = DateTime.UtcNow
        };

        _context.Files.Add(metadata);
        await _context.SaveChangesAsync();

        return Ok(metadata);
    }

    // Скачивание файла (для сервиса анализа)
    [HttpGet("{id}")]
    public async Task<IActionResult> GetFile(Guid id)
    {
        var metadata = await _context.Files.FindAsync(id);
        if (metadata == null) return NotFound();

        if (!System.IO.File.Exists(metadata.FilePath)) return NotFound("File on disk not found");

        var bytes = await System.IO.File.ReadAllBytesAsync(metadata.FilePath);
        return File(bytes, "application/octet-stream", metadata.FileName);
    }
}