using EsportsArena.Shared;
using EsportsArena.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace EsportsArena.Web.Controllers.Api;

[ApiController]
[Route("api/dashboard")]
public class DashboardApiController : ControllerBase
{
    private readonly ArenaService _arena;

    public DashboardApiController(ArenaService arena) => _arena = arena;

    [HttpGet]
    public async Task<ActionResult<DashboardSummaryDto>> Get()
        => Ok(await _arena.GetDashboardSummaryAsync());
}
