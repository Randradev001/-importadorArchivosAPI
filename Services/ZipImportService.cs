using System.IO.Compression;
using ImportadorArchivosApi.Data;
using ImportadorArchivosApi.Models;
using Microsoft.EntityFrameworkCore;

namespace ImportadorArchivosApi.Services;

public class ZipImportService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly AppDbContext _dbContext;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ZipImportService> _logger;

    public ZipImportService(
        IHttpClientFactory httpClientFactory,
        AppDbContext dbContext,
        IConfiguration configuration,
        ILogger<ZipImportService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _dbContext = dbContext;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<int> ImportAsync()
    {
        var zipUrl = _configuration["ExternalApi:ZipUrl"];

        if (string.IsNullOrWhiteSpace(zipUrl))
        {
            throw new Exception("No está configurada la URL del ZIP en appsettings.json.");
        }

        var httpClient = _httpClientFactory.CreateClient();

        _logger.LogInformation("Descargando ZIP desde: {ZipUrl}", zipUrl);

        using var response = await httpClient.GetAsync(zipUrl);

        response.EnsureSuccessStatusCode();

        await using var zipStream = await response.Content.ReadAsStreamAsync();

        using var archive = new ZipArchive(zipStream, ZipArchiveMode.Read);

        var filesToInsert = new List<ImportedFile>();

        foreach (var entry in archive.Entries)
        {
            // Esto evita procesar carpetas dentro del ZIP
            if (string.IsNullOrWhiteSpace(entry.Name))
            {
                continue;
            }

            var fileName = entry.FullName;

            var alreadyExists = await _dbContext.ImportedFiles
                .AnyAsync(x => x.FileName == fileName);

            if (alreadyExists)
            {
                _logger.LogInformation("Archivo ya existe, se omite: {FileName}", fileName);
                continue;
            }

            var extension = Path.GetExtension(entry.Name);

            var importedFile = new ImportedFile
            {
                FileName = fileName,
                FileSizeBytes = entry.Length,
                FileType = string.IsNullOrWhiteSpace(extension)
                    ? "SIN_EXTENSION"
                    : extension.Replace(".", "").ToUpper(),
                ImportedAt = DateTime.UtcNow
            };

            filesToInsert.Add(importedFile);
        }

        if (filesToInsert.Count == 0)
        {
            _logger.LogInformation("No hay archivos nuevos para insertar.");
            return 0;
        }

        await _dbContext.ImportedFiles.AddRangeAsync(filesToInsert);
        await _dbContext.SaveChangesAsync();

        _logger.LogInformation("Archivos insertados: {Count}", filesToInsert.Count);

        return filesToInsert.Count;
    }
}