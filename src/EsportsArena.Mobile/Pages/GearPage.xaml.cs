using EsportsArena.Mobile.Services;
using EsportsArena.Shared;

namespace EsportsArena.Mobile.Pages;

public partial class GearPage : ContentPage
{
    private readonly ArenaApiClient _api;
    private readonly SessionService _session;
    private GearItemDto? _editing;

    public GearPage(ArenaApiClient api, SessionService session)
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
            GearList.ItemsSource = await _api.GetGearAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Connection Error", ex.Message, "OK");
        }
    }

    private void OnNewClicked(object? sender, EventArgs e)
    {
        _editing = null;
        EditorTitle.Text = "Add Gear Item";
        NameEntry.Text = "";
        CategoryEntry.Text = "Headset";
        SerialEntry.Text = $"GEAR-{Random.Shared.Next(100, 999)}";
        TotalQtyEntry.Text = "5";
        AvailQtyEntry.Text = "5";
        EditorCard.IsVisible = true;
    }

    private async void OnEditItemClicked(object? sender, EventArgs e)
    {
        if (!_session.IsOrganizer)
        {
            await DisplayAlertAsync("Role Restriction", "Only Organizers can edit gear inventory.", "OK");
            return;
        }
        if ((sender as Button)?.CommandParameter is not GearItemDto g) return;
        _editing = g;
        EditorTitle.Text = $"Edit {g.SerialCode}";
        NameEntry.Text = g.Name;
        CategoryEntry.Text = g.Category;
        SerialEntry.Text = g.SerialCode;
        TotalQtyEntry.Text = g.TotalQuantity.ToString();
        AvailQtyEntry.Text = g.AvailableQuantity.ToString();
        EditorCard.IsVisible = true;
    }

    private void OnCancelClicked(object? sender, EventArgs e) => EditorCard.IsVisible = false;

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        var dto = _editing ?? new GearItemDto();
        dto.Name = NameEntry.Text?.Trim() ?? "";
        dto.Category = string.IsNullOrWhiteSpace(CategoryEntry.Text) ? "Headset" : CategoryEntry.Text.Trim();
        dto.SerialCode = SerialEntry.Text?.Trim().ToUpperInvariant() ?? "";
        dto.TotalQuantity = int.TryParse(TotalQtyEntry.Text, out var total) && total > 0 ? total : 1;
        dto.AvailableQuantity = int.TryParse(AvailQtyEntry.Text, out var avail) ? Math.Min(avail, dto.TotalQuantity) : dto.TotalQuantity;

        if (string.IsNullOrWhiteSpace(dto.Name) || string.IsNullOrWhiteSpace(dto.SerialCode))
        {
            await DisplayAlertAsync("Validation", "Gear Name and Asset Code are required.", "OK");
            return;
        }

        var (ok, err) = _editing == null
            ? await _api.CreateGearAsync(dto)
            : await _api.UpdateGearAsync(dto);

        if (!ok)
        {
            await DisplayAlertAsync("Error", err ?? "Failed to save gear.", "OK");
            return;
        }

        EditorCard.IsVisible = false;
        await LoadAsync();
    }

    private async void OnDeleteItemClicked(object? sender, EventArgs e)
    {
        if (!_session.IsOrganizer)
        {
            await DisplayAlertAsync("Role Restriction", "Only Organizers can delete gear items.", "OK");
            return;
        }
        if ((sender as Button)?.CommandParameter is not GearItemDto g) return;
        if (!await DisplayAlertAsync("Confirm Delete", $"Delete gear '{g.Name}'?", "Delete", "Cancel")) return;

        var (ok, err) = await _api.DeleteGearAsync(g.Id);
        if (!ok)
        {
            await DisplayAlertAsync("Error", err ?? "Delete failed.", "OK");
            return;
        }
        await LoadAsync();
    }
}
