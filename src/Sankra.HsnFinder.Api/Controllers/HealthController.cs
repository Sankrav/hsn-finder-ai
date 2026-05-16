using Microsoft.AspNetCore.Mvc;

namespace Sankra.HsnFinder.Api.Controllers;

[ApiController]
public sealed class HealthController : ControllerBase
{
    [HttpGet("/health")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult Get()
        => Ok(new { status = "Healthy" });
}
