using EsportsArena.Shared;
using EsportsArena.Web.Data;
using EsportsArena.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EsportsArena.Web.Controllers.Api;

[ApiController]
[Route("api/auth")]
public class AuthApiController : ControllerBase
{
    private readonly AppDbContext _db;

    public AuthApiController(AppDbContext db) => _db = db;

    [HttpPost("login")]
    public async Task<ActionResult<AuthSessionDto>> Login([FromBody] LoginRequestDto req)
    {
        var id = req.Identifier.Trim();
        var player = await _db.Players
            .Include(p => p.Team)
            .FirstOrDefaultAsync(p =>
                (p.Email == id || p.InGameName == id) &&
                p.Password == req.Password &&
                p.IsActive);

        if (player == null)
            return Unauthorized("Invalid Email/IGN or password.");

        return Ok(new AuthSessionDto
        {
            PlayerId = player.Id,
            FullName = player.FullName,
            InGameName = player.InGameName,
            Email = player.Email,
            Role = player.Role,
            TeamId = player.TeamId,
            TeamName = player.Team?.Name,
            PrimaryGame = player.PrimaryGame,
            RankTier = player.RankTier
        });
    }

    [HttpPost("register")]
    public async Task<ActionResult<AuthSessionDto>> Register([FromBody] RegisterRequestDto req)
    {
        if (await _db.Players.AnyAsync(p => p.Email == req.Email))
            return BadRequest("Email is already registered.");

        var player = new Player
        {
            FullName = req.FullName.Trim(),
            InGameName = req.InGameName.Trim(),
            Email = req.Email.Trim(),
            PrimaryGame = req.PrimaryGame.Trim(),
            Password = req.Password,
            Role = req.Role == UserRole.Organizer ? UserRole.Player : req.Role,
            RankTier = "Unranked",
            InGameRole = "Flex",
            IsActive = true
        };

        _db.Players.Add(player);
        await _db.SaveChangesAsync();

        return Ok(new AuthSessionDto
        {
            PlayerId = player.Id,
            FullName = player.FullName,
            InGameName = player.InGameName,
            Email = player.Email,
            Role = player.Role,
            TeamId = player.TeamId,
            PrimaryGame = player.PrimaryGame,
            RankTier = player.RankTier
        });
    }
}
