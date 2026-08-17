using Microsoft.AspNetCore.Mvc;

namespace ContractCompanionFileApi.Controllers;

[ApiController]
public class HealthController : ControllerBase
{
    /// <summary>
    /// Health check endpoint
    /// </summary>
    [HttpGet("/health")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public ActionResult HealthCheck()
    {
        return Ok();
    }
}
