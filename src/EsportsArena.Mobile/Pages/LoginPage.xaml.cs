using EsportsArena.Mobile.Services;
using EsportsArena.Shared;

namespace EsportsArena.Mobile.Pages;

public partial class LoginPage : ContentPage
{
    private readonly ArenaApiClient _api;
    private readonly SessionService _session;

    public LoginPage(ArenaApiClient api, SessionService session)
    {
        InitializeComponent();
        _api = api;
        _session = session;
        ApiUrlEntry.Text = _api.BaseUrl;
    }

    private async void OnLoginClicked(object? sender, EventArgs e)
    {
        await PerformLoginAsync(IdentifierEntry.Text?.Trim() ?? "", PasswordEntry.Text ?? "");
    }

    private async void OnDemoOrganizerClicked(object? sender, EventArgs e)
        => await PerformLoginAsync("meiling@uthm.edu.my", "123456");

    private async void OnDemoWorkerClicked(object? sender, EventArgs e)
        => await PerformLoginAsync("worker@uthm.edu.my", "123456");

    private async void OnDemoCaptainClicked(object? sender, EventArgs e)
        => await PerformLoginAsync("aiman@uthm.edu.my", "123456");

    private async void OnDemoPlayerClicked(object? sender, EventArgs e)
        => await PerformLoginAsync("hafiz@uthm.edu.my", "123456");

    private async Task PerformLoginAsync(string identifier, string password)
    {
        ErrorLabel.IsVisible = false;
        if (!string.IsNullOrWhiteSpace(ApiUrlEntry.Text))
        {
            _api.BaseUrl = ApiUrlEntry.Text;
        }

        if (string.IsNullOrWhiteSpace(identifier) || string.IsNullOrWhiteSpace(password))
        {
            ErrorLabel.Text = "Please enter your Email/IGN and password.";
            ErrorLabel.IsVisible = true;
            return;
        }

        try
        {
            var (session, err) = await _api.LoginAsync(new LoginRequestDto
            {
                Identifier = identifier,
                Password = password
            });

            if (session == null)
            {
                ErrorLabel.Text = string.IsNullOrWhiteSpace(err) ? "Login failed." : err;
                ErrorLabel.IsVisible = true;
                return;
            }

            _session.CurrentUser = session;
            _api.SetSession(session);
            await Shell.Current.GoToAsync("//MainPage");
        }
        catch (Exception ex)
        {
            ErrorLabel.Text = $"Cannot reach Web API at {_api.BaseUrl}. Ensure EsportsArena.Web is running. ({ex.Message})";
            ErrorLabel.IsVisible = true;
        }
    }
}
