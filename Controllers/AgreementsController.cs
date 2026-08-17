using Microsoft.AspNetCore.Mvc;
using ContractCompanionFileApi.Models;
using ContractCompanionFileApi.Services;

namespace ContractCompanionFileApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AgreementsController : ControllerBase
{
    private readonly IAgreementService _agreementService;
    private readonly ICompanyService _companyService;
    private readonly IFileStorageService _fileStorageService;

    public AgreementsController(
        IAgreementService agreementService,
        ICompanyService companyService,
        IFileStorageService fileStorageService)
    {
        _agreementService = agreementService;
        _companyService = companyService;
        _fileStorageService = fileStorageService;
    }

    /// <summary>
    /// Get all agreements
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Agreement>>> GetAll(
        [FromQuery] string? format,
        [FromQuery] int? wpParentId,
        [FromQuery] string? wpStage)
    {
        var agreements = await _agreementService.GetAllAsync();

        // Apply filters
        if (wpParentId.HasValue)
        {
            agreements = agreements.Where(a => a.WpParentId == wpParentId.Value);
        }

        if (!string.IsNullOrEmpty(wpStage))
        {
            agreements = agreements.Where(a => a.WpStage == wpStage);
        }

        if (format?.ToLower() == "odata")
        {
            return Ok(new
            {
                ODataMetadata = "local://contract-companion-file-api/$metadata#Agreements",
                value = agreements
            });
        }

        return Ok(agreements);
    }

    /// <summary>
    /// Get agreement by ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<Agreement>> GetById(int id)
    {
        var agreement = await _agreementService.GetByIdAsync(id);

        if (agreement == null)
        {
            return NotFound(new { error = "Agreement not found" });
        }

        return Ok(agreement);
    }

    /// <summary>
    /// Get files for an agreement
    /// </summary>
    [HttpGet("{id}/files")]
    public async Task<ActionResult<IEnumerable<StoredFileInfo>>> GetFiles(int id)
    {
        var agreement = await _agreementService.GetByIdAsync(id);

        if (agreement == null)
        {
            return NotFound(new { error = "Agreement not found" });
        }

        var files = await _fileStorageService.ListFilesAsync(agreement.WpSite ?? $"/storage/agreements/Agreement{id}");
        return Ok(files);
    }

    /// <summary>
    /// Get parent company for an agreement
    /// </summary>
    [HttpGet("{id}/company")]
    public async Task<ActionResult<CompanyWithMetricsResponse>> GetCompany(int id)
    {
        var agreement = await _agreementService.GetByIdAsync(id);

        if (agreement == null)
        {
            return NotFound(new { error = "Agreement not found" });
        }

        if (!agreement.WpParentId.HasValue)
        {
            return NotFound(new { error = "Agreement has no parent company" });
        }

        var company = await _companyService.GetByInternalIdAsync(agreement.WpParentId.Value);

        if (company == null)
        {
            return NotFound(new { error = "Parent company not found" });
        }

        return Ok(company);
    }

    /// <summary>
    /// Create a new agreement
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<Agreement>> Create([FromBody] Agreement agreement)
    {
        var created = await _agreementService.CreateAsync(agreement);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>
    /// Update an agreement
    /// </summary>
    [HttpPut("{id}")]
    public async Task<ActionResult<Agreement>> Update(int id, [FromBody] Agreement agreement)
    {
        var updated = await _agreementService.UpdateAsync(id, agreement);

        if (updated == null)
        {
            return NotFound(new { error = "Agreement not found" });
        }

        return Ok(updated);
    }

    /// <summary>
    /// Partial update an agreement
    /// </summary>
    [HttpPatch("{id}")]
    public async Task<ActionResult<Agreement>> PartialUpdate(int id, [FromBody] Agreement agreement)
    {
        var updated = await _agreementService.UpdateAsync(id, agreement);

        if (updated == null)
        {
            return NotFound(new { error = "Agreement not found" });
        }

        return Ok(updated);
    }

    /// <summary>
    /// Delete an agreement
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<ActionResult> Delete(int id)
    {
        var deleted = await _agreementService.DeleteAsync(id);

        if (!deleted)
        {
            return NotFound(new { error = "Agreement not found" });
        }

        return Ok(new { message = "Agreement deleted" });
    }
}
