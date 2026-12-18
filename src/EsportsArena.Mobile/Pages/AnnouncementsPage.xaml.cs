using EsportsArena.Mobile.Services;
using EsportsArena.Shared;

namespace EsportsArena.Mobile.Pages;

public partial class AnnouncementsPage : ContentPage
{
    private readonly ArenaApiClient _api;
    private readonly SessionService _session;

    public AnnouncementsPage(ArenaApiClient api, SessionService session)
    {
        InitializeComponent();
        _api = api;
        _session = session;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        AddBtn.IsVisible = _session.IsOrganizer;
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            NoticesList.ItemsSource = await _api.GetAnnouncementsAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Connection Error", ex.Message, "OK");
        }
    }

    private void OnNewClicked(object? sender, EventArgs e)
    {
        TitleEntry.Text = "";
        CategoryEntry.Text = "Event";
        MessageEditor.Text = "";
        EditorCard.IsVisible = true;
    }

    private void OnCancelClicked(object? sender, EventArgs e) => EditorCard.IsVisible = false;

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TitleEntry.Text) || string.IsNullOrWhiteSpace(MessageEditor.Text))
        {
            await DisplayAlertAsync("Validation", "Title and Message are required.", "OK");
            return;
        }

        var (ok, err) = await _api.CreateAnnouncementAsync(new AnnouncementDto
        {
            Title = TitleEntry.Text.Trim(),
            Category = string.IsNullOrWhiteSpace(CategoryEntry.Text) ? "Event" : CategoryEntry.Text.Trim(),
            Message = MessageEditor.Text.Trim(),
            PostedBy = _session.CurrentUser?.InGameName ?? "KOSISWA_Admin",
            IsPinned = true
        });

        if (!ok)
        {
            await DisplayAlertAsync("Error", err ?? "Failed to post.", "OK");
            return;
        }

        EditorCard.IsVisible = false;
        await LoadAsync();
    }

    private async void OnDeleteClicked(object? sender, EventArgs e)
    {
        if (!_session.IsOrganizer)
        {
            await DisplayAlertAsync("Role Restriction", "Only KOSISWA Admin / Organizer can delete announcements.", "OK");
            return;
        }
        if ((sender as Button)?.CommandParameter is not AnnouncementDto a) return;
        if (!await DisplayAlertAsync("Confirm", $"Delete '{a.Title}'?", "Delete", "Cancel")) return;

        var (ok, err) = await _api.DeleteAnnouncementAsync(a.Id);
        if (!ok)
        {
            await DisplayAlertAsync("Error", err ?? "Delete failed.", "OK");
            return;
        }
        await LoadAsync();
    }
}
