using System.Security.Claims;
using EsportsArena.Shared;

namespace EsportsArena.Web.Services;

public static class ClaimsPrincipalExtensions
{
    public static int GetPlayerId(this ClaimsPrincipal user)
    {
        return int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
    }

    public static int? GetTeamId(this ClaimsPrincipal user)
    {
        return int.TryParse(user.FindFirstValue("TeamId"), out var id) ? id : null;
    }

    public static bool IsOrganizer(this ClaimsPrincipal user) => user.IsInRole(nameof(UserRole.Organizer));
    public static bool IsCaptain(this ClaimsPrincipal user) => user.IsInRole(nameof(UserRole.Captain));
    public static bool IsWorker(this ClaimsPrincipal user) => user.IsInRole(nameof(UserRole.Worker));
}
