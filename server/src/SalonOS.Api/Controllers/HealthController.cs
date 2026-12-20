using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalonOS.Api.Configuration;
using SalonOS.Api.Contracts.SystemHealth;
using SalonOS.Application.SystemHealth.GetReadiness;

namespace SalonOS.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route(ApiConstants.HealthRoute)]
public sealed class HealthController(GetReadinessHandler readiness) : ControllerBase
{
    [HttpGet(ApiConstants.LiveRoute)]
    public ActionResult<HealthResponseDto> Live() => Ok(new HealthResponseDto(ApiConstants.Healthy));

    [HttpGet(ApiConstants.ReadyRoute)]
    public async Task<ActionResult<HealthResponseDto>> Ready(CancellationToken cancellationToken)
    {
        var canConnect = await readiness.HandleAsync(cancellationToken);
        return canConnect
            ? Ok(new HealthResponseDto(ApiConstants.Healthy))
            : StatusCode(StatusCodes.Status503ServiceUnavailable, new HealthResponseDto(ApiConstants.Unavailable));
    }
}
