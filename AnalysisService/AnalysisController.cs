using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace AnalysisService.Controllers;

// DTO для получения запроса
public class AnalyzeRequest
{
    public Guid FileId { get; set; }
    public string StudentName { get; set; }
    public string AssignmentId { get; set; }
}

[ApiController]
[Route("[controller]")]
public class AnalysisController : ControllerBase
{
    private readonly AnalysisContext _context;
    private readonly IHttpClientFactory _httpClientFactory;

    public AnalysisController(AnalysisContext context, IHttpClientFactory httpClientFactory)
    {
        _context = context;
        _httpClientFactory = httpClientFactory;
    }

    [HttpPost("analyze")]
    public async Task<IActionResult> Analyze([FromBody] AnalyzeRequest request)
    {
        // 1. Скачиваем файл из FileStorageService
        // В docker-compose имя сервиса будет "filestorage"
        var client = _httpClientFactory.CreateClient();
        var storageUrl = $"http://filestorage:8080/Files/{request.FileId}";

        string fileContent = "";
        try
        {
            fileContent = await client.GetStringAsync(storageUrl);
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Failed to download file from storage: {ex.Message}");
        }

        // 2. Алгоритм плагиата (простой: сравнение хешей или текста)
        // Считаем хеш текста, чтобы найти дубликаты
        using var sha256 = SHA256.Create();
        var hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(fileContent));
        var hashString = Convert.ToBase64String(hashBytes);

        // Ищем в БД сдачу с таким же хешем и заданием, но более раннюю и другого студента
        var existingOriginal = await _context.Reports
            .Where(r => r.AssignmentId == request.AssignmentId
                     && r.ContentHash == hashString
                     && r.StudentName != request.StudentName)
            .OrderBy(r => r.AnalyzedAt)
            .FirstOrDefaultAsync();

        bool isPlagiarism = existingOriginal != null;
        string details = isPlagiarism
            ? $"Plagiarism detected! Copied from {existingOriginal.StudentName} (submitted {existingOriginal.AnalyzedAt})"
            : "Original work";

        // 3. Облако слов (QuickChart API)
        // Для простоты берем первые 1000 символов, чтобы не порвать URL
        var textForCloud = fileContent.Length > 1000 ? fileContent.Substring(0, 1000) : fileContent;
        // Очищаем текст для URL
        textForCloud = Uri.EscapeDataString(textForCloud);
        var wordCloudUrl = $"https://quickchart.io/wordcloud?text={textForCloud}&format=png";

        // 4. Сохраняем отчет
        var report = new AnalysisReport
        {
            Id = Guid.NewGuid(),
            WorkId = request.FileId,
            StudentName = request.StudentName,
            AssignmentId = request.AssignmentId,
            IsPlagiarism = isPlagiarism,
            PlagiarismDetails = details,
            WordCloudUrl = wordCloudUrl,
            ContentHash = hashString,
            AnalyzedAt = DateTime.UtcNow
        };

        _context.Reports.Add(report);
        await _context.SaveChangesAsync();

        return Ok(report);
    }

    [HttpGet("report/{workId}")]
    public async Task<IActionResult> GetReport(Guid workId)
    {
        var report = await _context.Reports.FirstOrDefaultAsync(r => r.WorkId == workId);
        if (report == null) return NotFound("Analysis not found or still in progress");
        return Ok(report);
    }
}