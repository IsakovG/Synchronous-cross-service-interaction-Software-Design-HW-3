using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace ApiGateway.Controllers;

// Класс-обертка, чтобы Swagger нарисовал кнопку "Choose File"
public class SubmitRequest
{
    public required IFormFile File { get; set; }
    public required string StudentName { get; set; }
    public required string AssignmentId { get; set; }
}

[ApiController]
[Route("api")]
public class GatewayController : ControllerBase
{
    private readonly IHttpClientFactory _httpClientFactory;
    private const string StorageUrl = "http://filestorage:8080/Files";
    private const string AnalysisUrl = "http://analysis:8080/Analysis";

    public GatewayController(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    // Сценарий 1: Студент загружает работу
    [HttpPost("submit")]
    public async Task<IActionResult> SubmitWork([FromForm] SubmitRequest request)
    {
        if (request.File == null) return BadRequest("File is required");

        var client = _httpClientFactory.CreateClient();

        // 1. Отправляем файл в FileStorage
        var content = new MultipartFormDataContent();
        content.Add(new StreamContent(request.File.OpenReadStream()), "file", request.File.FileName);
        content.Add(new StringContent(request.StudentName ?? "Unknown"), "studentName");
        content.Add(new StringContent(request.AssignmentId ?? "Unknown"), "assignmentId");

        var uploadResponse = await client.PostAsync($"{StorageUrl}/upload", content);

        if (!uploadResponse.IsSuccessStatusCode)
            return StatusCode((int)uploadResponse.StatusCode, "Error uploading file");

        // Читаем ответ от Storage
        var storageJson = await uploadResponse.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(storageJson);
        var fileId = doc.RootElement.GetProperty("id").GetGuid();

        // 2. Запускаем анализ
        var analyzeRequest = new
        {
            FileId = fileId,
            StudentName = request.StudentName,
            AssignmentId = request.AssignmentId
        };

        var analyzeResponse = await client.PostAsJsonAsync($"{AnalysisUrl}/analyze", analyzeRequest);

        if (!analyzeResponse.IsSuccessStatusCode)
            return StatusCode((int)analyzeResponse.StatusCode, "File uploaded, but analysis failed");

        var reportJson = await analyzeResponse.Content.ReadAsStringAsync();

        return Ok(new { Message = "Work submitted and analyzed successfully", Report = JsonSerializer.Deserialize<object>(reportJson) });
    }

    // Сценарий 2: Преподаватель просит отчет
    [HttpGet("works/{workId}/report")]
    public async Task<IActionResult> GetReport(Guid workId)
    {
        var client = _httpClientFactory.CreateClient();
        var response = await client.GetAsync($"{AnalysisUrl}/report/{workId}");

        if (!response.IsSuccessStatusCode) return NotFound("Report not found");

        var json = await response.Content.ReadAsStringAsync();
        return Ok(JsonSerializer.Deserialize<object>(json));
    }
}