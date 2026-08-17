using Microsoft.AspNetCore.Mvc;
using ContractCompanionFileApi.Models;
using ContractCompanionFileApi.Services;

namespace ContractCompanionFileApi.Controllers;

[ApiController]
[Route("api/companies")]
[Produces("application/json")]
public class CompaniesController : ControllerBase
{
    private readonly ICompanyService _companyService;

    public CompaniesController(ICompanyService companyService)
    {
        _companyService = companyService;
    }

    /// <summary>
    /// List all companies
    /// </summary>
    /// <remarks>Retrieve a paginated list of companies with contract metrics</remarks>
    [HttpGet]
    [ProducesResponseType(typeof(CompanyListResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HttpValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<CompanyListResponse>> ListCompanies(
        [FromQuery] string? Search,
        [FromQuery] string? Industry,
        [FromQuery] int? Page,
        [FromQuery] int? Limit)
    {
        var result = await _companyService.GetAllAsync(Search, Industry, Page ?? 1, Limit ?? 20);
        return Ok(result);
    }

    /// <summary>
    /// Create a new company
    /// </summary>
    /// <remarks>Create a new company record</remarks>
    [HttpPost]
    [ProducesResponseType(typeof(Company), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(HttpValidationProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<Company>> CreateCompany([FromBody] CreateCompanyRequest request)
    {
        var company = await _companyService.CreateAsync(request);
        return CreatedAtAction(nameof(GetCompany), new { companyId = company.Id }, company);
    }

    /// <summary>
    /// Get a company by ID
    /// </summary>
    /// <remarks>Retrieve detailed information about a specific company including metrics</remarks>
    [HttpGet("{companyId:guid}")]
    [ProducesResponseType(typeof(CompanyWithMetricsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<CompanyWithMetricsResponse>> GetCompany(Guid companyId)
    {
        var company = await _companyService.GetByIdAsync(companyId);
        if (company == null)
        {
            return NotFound(new ProblemDetails
            {
                Status = 404,
                Title = "Not Found",
                Detail = "Company not found"
            });
        }
        return Ok(company);
    }

    /// <summary>
    /// Update a company
    /// </summary>
    /// <remarks>Update an existing company record</remarks>
    [HttpPut("{companyId:guid}")]
    [ProducesResponseType(typeof(Company), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HttpValidationProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<Company>> UpdateCompany(Guid companyId, [FromBody] UpdateCompanyRequest request)
    {
        var company = await _companyService.UpdateAsync(companyId, request);
        if (company == null)
        {
            return NotFound(new ProblemDetails
            {
                Status = 404,
                Title = "Not Found",
                Detail = "Company not found"
            });
        }
        return Ok(company);
    }

    /// <summary>
    /// Partial update a company
    /// </summary>
    /// <remarks>Partially update an existing company record</remarks>
    [HttpPatch("{companyId:guid}")]
    [ProducesResponseType(typeof(Company), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HttpValidationProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<Company>> PatchCompany(Guid companyId, [FromBody] UpdateCompanyRequest request)
    {
        var company = await _companyService.UpdateAsync(companyId, request);
        if (company == null)
        {
            return NotFound(new ProblemDetails
            {
                Status = 404,
                Title = "Not Found",
                Detail = "Company not found"
            });
        }
        return Ok(company);
    }

    /// <summary>
    /// Delete a company
    /// </summary>
    /// <remarks>Delete a company. Fails if company has associated contracts.</remarks>
    [HttpDelete("{companyId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult> DeleteCompany(Guid companyId)
    {
        // Check if company has contracts
        var contracts = await _companyService.GetCompanyContractsAsync(companyId, null);
        if (contracts.Any())
        {
            return Conflict(new ProblemDetails
            {
                Status = 409,
                Title = "Conflict",
                Detail = "Cannot delete company with associated contracts"
            });
        }

        var deleted = await _companyService.DeleteAsync(companyId);
        if (!deleted)
        {
            return NotFound(new ProblemDetails
            {
                Status = 404,
                Title = "Not Found",
                Detail = "Company not found"
            });
        }
        return NoContent();
    }

    /// <summary>
    /// List company contracts
    /// </summary>
    /// <remarks>Retrieve all contracts associated with a specific company</remarks>
    [HttpGet("{companyId:guid}/contracts")]
    [ProducesResponseType(typeof(List<Contract>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<List<Contract>>> ListCompanyContracts(Guid companyId, [FromQuery] string? status)
    {
        var company = await _companyService.GetByIdAsync(companyId);
        if (company == null)
        {
            return NotFound(new ProblemDetails
            {
                Status = 404,
                Title = "Not Found",
                Detail = "Company not found"
            });
        }

        var contracts = await _companyService.GetCompanyContractsAsync(companyId, status);
        return Ok(contracts);
    }
}
