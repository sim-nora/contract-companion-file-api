using Microsoft.AspNetCore.Mvc;
using ContractCompanionFileApi.Models;
using ContractCompanionFileApi.Services;

namespace ContractCompanionFileApi.Controllers;

[ApiController]
[Route("api/documents")]
[Produces("application/json")]
public class DocumentsController : ControllerBase
{
    private readonly IFileStorageService _fileStorageService;

    public DocumentsController(IFileStorageService fileStorageService)
    {
        _fileStorageService = fileStorageService;
    }

    /// <summary>
    /// Delete a document by ID
    /// </summary>
    /// <remarks>Permanently delete a document using only the document ID</remarks>
    [HttpDelete("{documentId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult> DeleteDocumentDirect(Guid documentId)
    {
        var deleted = await _fileStorageService.DeleteDocumentDirectAsync(documentId);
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
