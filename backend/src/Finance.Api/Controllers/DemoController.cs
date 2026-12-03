using Finance.Api.Data.Seed;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Finance.Api.Controllers;

public sealed record DemoAccountDto(string Email, string Password);

/// <summary>Tells the login page whether a demo account exists on this server, so it can offer a one-click demo login.</summary>
[ApiController]
[Route("api/demo")]
public sealed class DemoController(IOptions<DemoSettings> settings) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<DemoAccountDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<DemoAccountDto> Get() =>
        settings.Value.Demo ? new DemoAccountDto(settings.Value.DemoEmail, settings.Value.DemoPassword) : NotFound();
}
