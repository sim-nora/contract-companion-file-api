using Microsoft.AspNetCore.Mvc;
using ContractCompanionFileApi.Models;
using ContractCompanionFileApi.Services;

namespace ContractCompanionFileApi.Controllers;

[ApiController]
[Route("api/contracts")]
[Produces("application/json")]
public class ContractsController : ControllerBase
{
    private readonly IContractService _contractService;
    private readonly IFileStorageService _fileStorageService;

    public ContractsController(IContractService contractService, IFileStorageService fileStorageService)
    {
        _contractService = contractService;
        _fileStorageService = fileStorageService;
    }

    /// <summary>
    /// List all contracts
    /// </summary>
    /// <remarks>Retrieve a paginated list of contracts with optional filtering and sorting</remarks>
    [HttpGet]
    [ProducesResponseType(typeof(ContractListResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HttpValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ContractListResponse>> ListContracts(
        [FromQuery] string? Search,
        [FromQuery] string? Status,
        [FromQuery] string? Type,
        [FromQuery] Guid? CompanyId,
        [FromQuery] DateOnly? DateFrom,
        [FromQuery] DateOnly? DateTo,
        [FromQuery] string? DateField,
        [FromQuery] string? SortBy,
        [FromQuery] string? SortOrder,
        [FromQuery] int? Page,
        [FromQuery] int? Limit)
    {
        var result = await _contractService.GetAllAsync(
            Search, Status, Type, CompanyId,
            DateFrom, DateTo, DateField,
            SortBy, SortOrder,
            Page ?? 1, Limit ?? 20);
        return Ok(result);
    }

    /// <summary>
    /// Create a new contract
    /// </summary>
    /// <remarks>Create a new contract with the provided details</remarks>
    [HttpPost]
    [ProducesResponseType(typeof(Contract), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(HttpValidationProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<Contract>> CreateContract([FromBody] CreateContractRequest request)
    {
        var contract = await _contractService.CreateAsync(request);
        return CreatedAtAction(nameof(GetContract), new { contractId = contract.Id }, contract);
    }

    /// <summary>
    /// Get a contract by ID
    /// </summary>
    /// <remarks>Retrieve detailed information about a specific contract</remarks>
    [HttpGet("{contractId:guid}")]
    [ProducesResponseType(typeof(Contract), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<Contract>> GetContract(Guid contractId)
    {
        var contract = await _contractService.GetByIdAsync(contractId);
        if (contract == null)
        {
            return NotFound(new ProblemDetails
            {
                Status = 404,
                Title = "Not Found",
                Detail = "Contract not found"
            });
        }
        return Ok(contract);
    }

    /// <summary>
    /// Update a contract
    /// </summary>
    /// <remarks>Update an existing contract. Status changes are tracked in statusHistory.</remarks>
    [HttpPut("{contractId:guid}")]
    [ProducesResponseType(typeof(Contract), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HttpValidationProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<Contract>> UpdateContract(Guid contractId, [FromBody] UpdateContractRequest request)
    {
        var contract = await _contractService.UpdateAsync(contractId, request);
        if (contract == null)
        {
            return NotFound(new ProblemDetails
            {
                Status = 404,
                Title = "Not Found",
                Detail = "Contract not found"
            });
        }
        return Ok(contract);
    }

    /// <summary>
    /// Partial update a contract
    /// </summary>
    /// <remarks>Partially update an existing contract. Status changes are tracked in statusHistory.</remarks>
    [HttpPatch("{contractId:guid}")]
    [ProducesResponseType(typeof(Contract), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HttpValidationProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<Contract>> PatchContract(Guid contractId, [FromBody] UpdateContractRequest request)
    {
        var contract = await _contractService.UpdateAsync(contractId, request);
        if (contract == null)
        {
            return NotFound(new ProblemDetails
            {
                Status = 404,
                Title = "Not Found",
                Detail = "Contract not found"
            });
        }
        return Ok(contract);
    }

    /// <summary>
    /// Delete a contract
    /// </summary>
    /// <remarks>Permanently delete a contract and all associated documents</remarks>
    [HttpDelete("{contractId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult> DeleteContract(Guid contractId)
    {
        var deleted = await _contractService.DeleteAsync(contractId);
        if (!deleted)
        {
            return NotFound(new ProblemDetails
            {
                Status = 404,
                Title = "Not Found",
                Detail = "Contract not found"
            });
        }
        return NoContent();
    }

    /// <summary>
    /// Get status history
    /// </summary>
    /// <remarks>Retrieve the complete status change history for a contract</remarks>
    [HttpGet("{contractId:guid}/status-history")]
    [ProducesResponseType(typeof(List<StatusHistoryEntry>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<List<StatusHistoryEntry>>> GetContractStatusHistory(Guid contractId)
    {
        var contract = await _contractService.GetByIdAsync(contractId);
        if (contract == null)
        {
            return NotFound(new ProblemDetails
            {
                Status = 404,
                Title = "Not Found",
                Detail = "Contract not found"
            });
        }

        var history = await _contractService.GetStatusHistoryAsync(contractId);
        return Ok(history);
    }

    /// <summary>
    /// Get contract metrics
    /// </summary>
    /// <remarks>Retrieve aggregate metrics for all contracts</remarks>
    [HttpGet("metrics")]
    [ProducesResponseType(typeof(ContractMetrics), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ContractMetrics>> GetContractMetrics()
    {
        var metrics = await _contractService.GetMetricsAsync();
        return Ok(metrics);
    }

    /// <summary>
    /// List contract documents and folders
    /// </summary>
    /// <remarks>Retrieve all documents and folders at the specified path. Use the 'path' query parameter to navigate into subfolders.</remarks>
    [HttpGet("{contractId:guid}/documents")]
    [ProducesResponseType(typeof(List<ContractDocument>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<List<ContractDocument>>> ListContractDocuments(Guid contractId, [FromQuery] string? path)
    {
        var contract = await _contractService.GetByIdAsync(contractId);
        if (contract == null)
        {
            return NotFound(new ProblemDetails
            {
                Status = 404,
                Title = "Not Found",
                Detail = "Contract not found"
            });
        }

        var documents = await _fileStorageService.ListDocumentsAsync(contractId, path);
        return Ok(documents);
    }

    /// <summary>
    /// Upload a document
    /// </summary>
    /// <remarks>Upload a new document to a contract. Use the 'path' query parameter to upload to a subfolder. Max file size is 10MB.</remarks>
    [HttpPost("{contractId:guid}/documents")]
    [ProducesResponseType(typeof(ContractDocument), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [RequestSizeLimit(10 * 1024 * 1024)] // 10MB
    public async Task<ActionResult<ContractDocument>> UploadDocument(Guid contractId, [FromQuery] string? path, IFormFile file)
    {
        var contract = await _contractService.GetByIdAsync(contractId);
        if (contract == null)
        {
            return NotFound(new ProblemDetails
            {
                Status = 404,
                Title = "Not Found",
                Detail = "Contract not found"
            });
        }

        if (file == null || file.Length == 0)
        {
            return BadRequest(new ProblemDetails
            {
                Status = 400,
                Title = "Bad Request",
                Detail = "No file provided"
            });
        }

        using var stream = file.OpenReadStream();
        var document = await _fileStorageService.UploadDocumentAsync(contractId, path, file.FileName, stream, file.ContentType);

        return CreatedAtAction(nameof(DownloadDocument), new { contractId, documentId = document.Id }, document);
    }

    /// <summary>
    /// Download a document
    /// </summary>
    /// <remarks>Download a specific document file</remarks>
    [HttpGet("{contractId:guid}/documents/{documentId:guid}")]
    [ProducesResponseType(typeof(byte[]), StatusCodes.Status200OK, "application/octet-stream")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult> DownloadDocument(Guid contractId, Guid documentId)
    {
        var result = await _fileStorageService.DownloadDocumentAsync(contractId, documentId);
        if (result == null)
        {
            return NotFound(new ProblemDetails
            {
                Status = 404,
                Title = "Not Found",
                Detail = "Document not found"
            });
        }

        return File(result.Value.Content, result.Value.Info.Type ?? "application/octet-stream", result.Value.Info.Name);
    }

    /// <summary>
    /// Delete a document
    /// </summary>
    /// <remarks>Permanently delete a document from a contract</remarks>
    [HttpDelete("{contractId:guid}/documents/{documentId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult> DeleteDocument(Guid contractId, Guid documentId)
    {
        var deleted = await _fileStorageService.DeleteDocumentAsync(contractId, documentId);
        if (!deleted)
        {
            return NotFound(new ProblemDetails
            {
                Status = 404,
                Title = "Not Found",
                Detail = "Document not found"
            });
        }
        return NoContent();
    }
}
