using ImportadorArchivosApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace ImportadorArchivosApi.Controllers;

[ApiController]
[Route("api/import")]
public class ImportController : ControllerBase
{
    private readonly ZipImportService _zipImportService;

    public ImportController(ZipImportService zipImportService)
    {
        _zipImportService = zipImportService;
    }

    [HttpPost("run")]
    public async Task<IActionResult> Run()
    {
        try
        {
            var insertedFiles = await _zipImportService.ImportAsync();

            return Ok(new
            {
                message = "Proceso ejecutado correctamente.",
                insertedFiles
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new
            {
                message = "Error ejecutando importación.",
                error = ex.Message
            });
        }
    }
}