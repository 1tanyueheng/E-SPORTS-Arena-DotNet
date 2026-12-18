using EsportsArena.Mobile.Pages;
using EsportsArena.Mobile.Services;
using Microsoft.Extensions.Logging;

namespace EsportsArena.Mobile;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        builder.Services.AddSingleton<ArenaApiClient>();
        builder.Services.AddSingleton<SessionService>();
        builder.Services.AddTransient<LoginPage>();
        builder.Services.AddTransient<MainPage>();
        builder.Services.AddTransient<PlayersPage>();
        builder.Services.AddTransient<TeamsPage>();
        builder.Services.AddTransient<TournamentsPage>();
        builder.Services.AddTransient<BookingsPage>();
        builder.Services.AddTransient<GearPage>();
        builder.Services.AddTransient<AnnouncementsPage>();
        builder.Services.AddTransient<RoomOpsPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
