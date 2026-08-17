using Microsoft.AspNetCore.Mvc;
using ContractCompanionFileApi.Models;
using ContractCompanionFileApi.Services;

namespace ContractCompanionFileApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FilesController : ControllerBase
{
    private readonly IFileStorageService _fileStorageService;
    private readonly ICompanyService _companyService;
    private readonly IAgreementService _agreementService;

    public FilesController(
        IFileStorageService fileStorageService,
        ICompanyService companyService,
        IAgreementService agreementService)
    {
        _fileStorageService = fileStorageService;
        _companyService = companyService;
        _agreementService = agreementService;
    }

    private async Task<string?> GetWpSiteAsync(string entityType, int entityId)
    {
        if (entityType.Equals("company", StringComparison.OrdinalIgnoreCase))
        {
            var company = await _companyService.GetByInternalIdAsync(entityId);
            return company?.WpSite;
        }
        else if (entityType.Equals("agreement", StringComparison.OrdinalIgnoreCase))
        {
            var agreement = await _agreementService.GetByIdAsync(entityId);
            return agreement?.WpSite;
        }
        return null;
    }

    /// <summary>
    /// List files for an entity (company or agreement)
    /// </summary>
    [HttpGet("{entityType}/{entityId}")]
    public async Task<ActionResult<IEnumerable<StoredFileInfo>>> ListFiles(string entityType, int entityId)
    {
        var wpSite = await GetWpSiteAsync(entityType, entityId);

        if (wpSite == null)
        {
            return NotFound(new { error = $"{entityType} not found" });
        }

        var files = await _fileStorageService.ListFilesAsync(wpSite);
        return Ok(files);
    }

    /// <summary>
    /// Download a specific file
    /// </summary>
    [HttpGet("{entityType}/{entityId}/{fileName}")]
    public async Task<ActionResult> DownloadFile(string entityType, int entityId, string fileName)
    {
        var wpSite = await GetWpSiteAsync(entityType, entityId);

        if (wpSite == null)
        {
            return NotFound(new { error = $"{entityType} not found" });
        }

        var file = await _fileStorageService.GetFileAsync(wpSite, fileName);

        if (file == null)
        {
            return NotFound(new { error = "File not found" });
        }

        return File(file.Value.Content, file.Value.Info.MimeType ?? "application/octet-stream", fileName);
    }

    /// <summary>
    /// Upload file(s) to an entity
    /// </summary>
    [HttpPost("{entityType}/{entityId}")]
    public async Task<ActionResult<IEnumerable<FileUploadResult>>> UploadFiles(
        string entityType,
        int entityId,
        [FromForm] List<IFormFile> files)
    {
        var wpSite = await GetWpSiteAsync(entityType, entityId);

        if (wpSite == null)
        {
            return NotFound(new { error = $"{entityType} not found" });
        }

        if (files == null || files.Count == 0)
        {
            return BadRequest(new { error = "No files uploaded" });
        }

        var results = new List<FileUploadResult>();

        foreach (var file in files)
        {
            using var stream = file.OpenReadStream();
            var result = await _fileStorageService.UploadFileAsync(
                wpSite,
                file.FileName,
                stream,
                file.ContentType);
            results.Add(result);
        }

        return CreatedAtAction(nameof(ListFiles), new { entityType, entityId }, results);
    }

    /// <summary>
    /// Create a folder
    /// </summary>
    [HttpPost("{entityType}/{entityId}/folder")]
    public async Task<ActionResult<StoredFileInfo>> CreateFolder(
        string entityType,
        int entityId,
        [FromBody] CreateFolderRequest request)
    {
        if (string.IsNullOrEmpty(request?.Name))
        {
            return BadRequest(new { error = "Folder name is required" });
        }

        var wpSite = await GetWpSiteAsync(entityType, entityId);

        if (wpSite == null)
        {
            return NotFound(new { error = $"{entityType} not found" });
        }

        var folder = await _fileStorageService.CreateFolderAsync(wpSite, request.Name);
        return CreatedAtAction(nameof(ListFiles), new { entityType, entityId }, folder);
    }

    /// <summary>
    /// Delete a file
    /// </summary>
    [HttpDelete("{entityType}/{entityId}/{fileName}")]
    public async Task<ActionResult> DeleteFile(string entityType, int entityId, string fileName)
    {
        var wpSite = await GetWpSiteAsync(entityType, entityId);

        if (wpSite == null)
        {
            return NotFound(new { error = $"{entityType} not found" });
        }

        var deleted = await _fileStorageService.DeleteFileAsync(wpSite, fileName);

        if (!deleted)
        {
            return NotFound(new { error = "File not found" });
        }

        return Ok(new { message = "File deleted", fileName });
    }

    /// <summary>
    /// Delete a folder
    /// </summary>
    [HttpDelete("{entityType}/{entityId}/folder/{folderName}")]
    public async Task<ActionResult> DeleteFolder(string entityType, int entityId, string folderName)
    {
        var wpSite = await GetWpSiteAsync(entityType, entityId);

        if (wpSite == null)
        {
            return NotFound(new { error = $"{entityType} not found" });
        }

        var deleted = await _fileStorageService.DeleteFolderAsync(wpSite, folderName);

        if (!deleted)
        {
            return NotFound(new { error = "Folder not found" });
        }

        return Ok(new { message = "Folder deleted", folderName });
    }
}

public class CreateFolderRequest
{
    public string? Name { get; set; }
}
