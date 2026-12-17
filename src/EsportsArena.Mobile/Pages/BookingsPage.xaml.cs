using EsportsArena.Mobile.Services;
using EsportsArena.Shared;

namespace EsportsArena.Mobile.Pages;

public partial class BookingsPage : ContentPage
{
    private readonly ArenaApiClient _api;
    private readonly SessionService _session;
    private List<GamingStationDto> _stations = new();
    private List<PlayerDto> _players = new();
    private StationBookingDto? _editing;

    public BookingsPage(ArenaApiClient api, SessionService session)
    {
        InitializeComponent();
        _api = api;
        _session = session;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            _stations = await _api.GetStationsAsync();
            BookingsList.ItemsSource = await _api.GetBookingsAsync();
            StationPicker.ItemsSource = _stations.Select(s => $"{s.StationCode} ({s.Status})").ToList();

            if (_session.IsOrganizer)
            {
                _players = await _api.GetPlayersAsync();
                PlayerPicker.ItemsSource = _players.Select(p => p.InGameName).ToList();
                PlayerPicker.IsVisible = true;
                LockedPlayerLabel.IsVisible = false;
            }
            else
            {
                PlayerPicker.IsVisible = false;
                LockedPlayerLabel.IsVisible = true;
                LockedPlayerLabel.Text = $"Booking As: {_session.CurrentUser?.InGameName ?? "Me"}";
            }
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Connection Error", ex.Message, "OK");
        }
    }

    private void OnNewClicked(object? sender, EventArgs e)
    {
        _editing = null;
        EditorTitle.Text = "New Station Booking";
        if (_stations.Count > 0) StationPicker.SelectedIndex = 0;
        if (_session.IsOrganizer && _players.Count > 0) PlayerPicker.SelectedIndex = 0;
        PurposeEntry.Text = "Team Scrim";
        BookingDatePicker.Date = DateTime.Today.AddDays(1);
        StartTimePicker.Time = new TimeSpan(14, 0, 0);
        DurationHoursEntry.Text = "2";
        EditorCard.IsVisible = true;
    }

    private async void OnEditItemClicked(object? sender, EventArgs e)
    {
        if ((sender as Button)?.CommandParameter is not StationBookingDto b) return;
        if (!_session.IsOrganizer && b.PlayerId != _session.CurrentUser?.PlayerId)
        {
            await DisplayAlertAsync("Role Restriction", "You can only edit your own bookings.", "OK");
            return;
        }

        _editing = b;
        EditorTitle.Text = $"Edit {b.BookingCode}";
        StationPicker.SelectedIndex = _stations.FindIndex(s => s.Id == b.GamingStationId);
        if (_session.IsOrganizer)
        {
            PlayerPicker.SelectedIndex = _players.FindIndex(p => p.Id == b.PlayerId);
        }
        PurposeEntry.Text = b.Purpose;
        BookingDatePicker.Date = b.StartTime.Date;
        StartTimePicker.Time = b.StartTime.TimeOfDay;
        DurationHoursEntry.Text = Math.Max(1, (int)(b.EndTime - b.StartTime).TotalHours).ToString();
        EditorCard.IsVisible = true;
    }

    private void OnCancelClicked(object? sender, EventArgs e) => EditorCard.IsVisible = false;

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        if (StationPicker.SelectedIndex < 0)
        {
            await DisplayAlertAsync("Validation", "Select a Gaming Station.", "OK");
            return;
        }

        int playerId;
        if (_session.IsOrganizer)
        {
            if (PlayerPicker.SelectedIndex < 0)
            {
                await DisplayAlertAsync("Validation", "Select a Player.", "OK");
                return;
            }
            playerId = _players[PlayerPicker.SelectedIndex].Id;
        }
        else
        {
            playerId = _session.CurrentUser?.PlayerId ?? 0;
        }

        var selectedDate = BookingDatePicker.Date ?? DateTime.Today;
        var selectedTime = StartTimePicker.Time ?? TimeSpan.FromHours(14);
        var start = selectedDate.Add(selectedTime);
        var hours = int.TryParse(DurationHoursEntry.Text, out var h) && h > 0 ? h : 2;

        var dto = _editing ?? new StationBookingDto();
        dto.GamingStationId = _stations[StationPicker.SelectedIndex].Id;
        dto.PlayerId = playerId;
        dto.Purpose = string.IsNullOrWhiteSpace(PurposeEntry.Text) ? "Team Scrim" : PurposeEntry.Text.Trim();
        dto.StartTime = start;
        dto.EndTime = start.AddHours(hours);
        dto.Status = BookingStatus.Confirmed;

        var (ok, err) = _editing == null
            ? await _api.CreateBookingAsync(dto)
            : await _api.UpdateBookingAsync(dto);

        if (!ok)
        {
            await DisplayAlertAsync("Booking Conflict / Error", err ?? "Could not save booking.", "OK");
            return;
        }

        EditorCard.IsVisible = false;
        await LoadAsync();
    }

    private async void OnPassClicked(object? sender, EventArgs e)
    {
        if ((sender as Button)?.CommandParameter is not StationBookingDto b) return;
        await DisplayAlertAsync(
            "E-S.P.O.R.T.S Arena Check-In Pass",
            $"Pass Code: {b.BookingCode}\nStation: {b.StationCode}\nPlayer: {b.PlayerIgn}\nTime: {b.StartTime:dd MMM HH:mm} - {b.EndTime:HH:mm}\nStatus: {b.Status}",
            "Close");
    }

    private async void OnDeleteItemClicked(object? sender, EventArgs e)
    {
        if ((sender as Button)?.CommandParameter is not StationBookingDto b) return;
        if (!_session.IsOrganizer && b.PlayerId != _session.CurrentUser?.PlayerId)
        {
            await DisplayAlertAsync("Role Restriction", "You can only cancel/delete your own bookings.", "OK");
            return;
        }
        if (!await DisplayAlertAsync("Confirm Delete", $"Delete booking {b.BookingCode}?", "Delete", "Cancel")) return;

        var (ok, err) = await _api.DeleteBookingAsync(b.Id);
        if (!ok)
        {
            await DisplayAlertAsync("Error", err ?? "Delete failed.", "OK");
            return;
        }
        await LoadAsync();
    }
}
