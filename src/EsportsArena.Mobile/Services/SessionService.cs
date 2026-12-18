using EsportsArena.Shared;

namespace EsportsArena.Mobile.Services;

public class SessionService
{
    public AuthSessionDto? CurrentUser { get; set; }

    public bool IsLoggedIn => CurrentUser != null;
    public bool IsOrganizer => CurrentUser?.Role == UserRole.Organizer;
    public bool IsCaptain => CurrentUser?.Role == UserRole.Captain;
    public bool IsWorker => CurrentUser?.Role == UserRole.Worker;
    public bool IsPlayer => CurrentUser?.Role == UserRole.Player;

    public string RoleLabel => CurrentUser == null
        ? "Guest"
        : $"{CurrentUser.InGameName} • {CurrentUser.Role}";

    public void SignOut() => CurrentUser = null;
}
