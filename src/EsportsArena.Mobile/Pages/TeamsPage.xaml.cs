using EsportsArena.Mobile.Services;
using EsportsArena.Shared;

namespace EsportsArena.Mobile.Pages;

public partial class TeamsPage : ContentPage
{
    private readonly ArenaApiClient _api;
    private readonly SessionService _session;
    private TeamDto? _editing;
    private TeamDto? _selectedRosterTeam;
    private List<PlayerDto> _freeAgents = new();

    public TeamsPage(ArenaApiClient api, SessionService session)
    {
        InitializeComponent();
        _api = api;
        _session = session;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        AddBtn.IsVisible = !_session.IsWorker;
        AddBtn.Text = _session.IsOrganizer ? "+ Add Team" : "+ Register Team";
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            TeamsList.ItemsSource = await _api.GetTeamsAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Connection Error", ex.Message, "OK");
        }
    }

    private bool CanManageTeam(int teamId)
        => _session.IsOrganizer || (_session.IsCaptain && _session.CurrentUser?.TeamId == teamId);

    private void OnNewClicked(object? sender, EventArgs e)
    {
        _editing = null;
        EditorTitle.Text = "Create Esports Team";
        NameEntry.Text = "";
        TagEntry.Text = "";
        GameEntry.Text = "Valorant";
        CaptainEntry.Text = "";
        CoachEntry.Text = "";
        EditorCard.IsVisible = true;
    }

    private async void OnEditItemClicked(object? sender, EventArgs e)
    {
        if ((sender as Button)?.CommandParameter is not TeamDto t) return;
        if (!CanManageTeam(t.Id))
        {
            await DisplayAlertAsync("Role Restriction", "Captains can only edit their own team.", "OK");
            return;
        }
        _editing = t;
        EditorTitle.Text = $"Edit [{t.Tag}] {t.Name}";
        NameEntry.Text = t.Name;
        TagEntry.Text = t.Tag;
        GameEntry.Text = t.GameTitle;
        CaptainEntry.Text = t.CaptainName;
        CoachEntry.Text = t.CoachName;
        EditorCard.IsVisible = true;
    }

    private void OnCancelClicked(object? sender, EventArgs e) => EditorCard.IsVisible = false;

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        var dto = _editing ?? new TeamDto();
        dto.Name = NameEntry.Text?.Trim() ?? "";
        dto.Tag = TagEntry.Text?.Trim().ToUpperInvariant() ?? "";
        dto.GameTitle = string.IsNullOrWhiteSpace(GameEntry.Text) ? "Valorant" : GameEntry.Text.Trim();
        dto.CaptainName = CaptainEntry.Text?.Trim() ?? "";
        dto.CoachName = CoachEntry.Text?.Trim();

        if (string.IsNullOrWhiteSpace(dto.Name) || string.IsNullOrWhiteSpace(dto.Tag))
        {
            await DisplayAlertAsync("Validation", "Team Name and Tag are required.", "OK");
            return;
        }

        var (ok, err) = _editing == null
            ? await _api.CreateTeamAsync(dto)
            : await _api.UpdateTeamAsync(dto);

        if (!ok)
        {
            await DisplayAlertAsync("Error", err ?? "Failed to save team.", "OK");
            return;
        }

        EditorCard.IsVisible = false;
        await LoadAsync();
    }

    private async void OnApproveTeamClicked(object? sender, EventArgs e)
    {
        if (!_session.IsOrganizer)
        {
            await DisplayAlertAsync("Role Restriction", "Only KOSISWA Admin / Organizer can approve registered teams.", "OK");
            return;
        }
        if ((sender as Button)?.CommandParameter is not TeamDto t) return;

        var (ok, err) = await _api.ApproveTeamAsync(t.Id, ApprovalStatus.Approved);
        if (!ok)
        {
            await DisplayAlertAsync("Error", err ?? "Approval failed.", "OK");
            return;
        }
        await DisplayAlertAsync("Approved", $"[{t.Tag}] {t.Name} is now Approved!", "OK");
        await LoadAsync();
    }

    private async void OnDeleteItemClicked(object? sender, EventArgs e)
    {
        if (!_session.IsOrganizer)
        {
            await DisplayAlertAsync("Role Restriction", "Only Organizers can delete teams.", "OK");
            return;
        }
        if ((sender as Button)?.CommandParameter is not TeamDto t) return;
        if (!await DisplayAlertAsync("Confirm Delete", $"Delete team [{t.Tag}] {t.Name}?", "Delete", "Cancel")) return;

        var (ok, err) = await _api.DeleteTeamAsync(t.Id);
        if (!ok)
        {
            await DisplayAlertAsync("Error", err ?? "Delete failed.", "OK");
            return;
        }
        await LoadAsync();
    }

    private async void OnRosterClicked(object? sender, EventArgs e)
    {
        if ((sender as Button)?.CommandParameter is not TeamDto t) return;
        _selectedRosterTeam = t;
        await LoadRosterAsync();
    }

    private async Task LoadRosterAsync()
    {
        if (_selectedRosterTeam == null) return;
        var canManage = CanManageTeam(_selectedRosterTeam.Id);
        RosterHeader.Text = $"[{_selectedRosterTeam.Tag}] {_selectedRosterTeam.Name} Roster";
        RecruitPanel.IsVisible = canManage;
        RosterList.ItemsSource = await _api.GetTeamMembersAsync(_selectedRosterTeam.Id);

        if (canManage)
        {
            var allPlayers = await _api.GetPlayersAsync();
            _freeAgents = allPlayers.Where(p => p.TeamId == null && p.IsActive).ToList();
            FreeAgentPicker.ItemsSource = _freeAgents.Select(p => $"{p.InGameName} ({p.PrimaryGame})").ToList();
            if (_freeAgents.Count > 0) FreeAgentPicker.SelectedIndex = 0;
        }

        RosterCard.IsVisible = true;
    }

    private void OnCloseRosterClicked(object? sender, EventArgs e) => RosterCard.IsVisible = false;

    private async void OnAddMemberClicked(object? sender, EventArgs e)
    {
        if (_selectedRosterTeam == null || !CanManageTeam(_selectedRosterTeam.Id)) return;
        if (FreeAgentPicker.SelectedIndex < 0 || FreeAgentPicker.SelectedIndex >= _freeAgents.Count)
        {
            await DisplayAlertAsync("No Free Agents", "No unassigned players available to recruit.", "OK");
            return;
        }

        var chosen = _freeAgents[FreeAgentPicker.SelectedIndex];
        var role = string.IsNullOrWhiteSpace(MemberRoleEntry.Text) ? "Flex" : MemberRoleEntry.Text.Trim();
        var (ok, err) = await _api.AddTeamMemberAsync(_selectedRosterTeam.Id, chosen.Id, role);
        if (!ok)
        {
            await DisplayAlertAsync("Error", err ?? "Could not add member.", "OK");
            return;
        }
        await LoadAsync();
        await LoadRosterAsync();
    }

    private async void OnEditMemberRoleClicked(object? sender, EventArgs e)
    {
        if (_selectedRosterTeam == null || (sender as Button)?.CommandParameter is not PlayerDto member) return;
        if (!CanManageTeam(_selectedRosterTeam.Id))
        {
            await DisplayAlertAsync("Role Restriction", "Only Organizers or this team's Captain can edit member roles.", "OK");
            return;
        }

        var newRole = await DisplayPromptAsync("Update In-Game Role", $"New role for {member.InGameName}:", initialValue: member.InGameRole);
        if (string.IsNullOrWhiteSpace(newRole)) return;

        var (ok, err) = await _api.UpdateTeamMemberRoleAsync(_selectedRosterTeam.Id, member.Id, newRole);
        if (!ok)
        {
            await DisplayAlertAsync("Error", err ?? "Could not update member role.", "OK");
            return;
        }
        await LoadRosterAsync();
    }

    private async void OnRemoveMemberClicked(object? sender, EventArgs e)
    {
        if (_selectedRosterTeam == null || (sender as Button)?.CommandParameter is not PlayerDto member) return;
        if (!CanManageTeam(_selectedRosterTeam.Id))
        {
            await DisplayAlertAsync("Role Restriction", "Only Organizers or this team's Captain can remove members.", "OK");
            return;
        }
        if (!await DisplayAlertAsync("Remove Member", $"Remove {member.InGameName} from [{_selectedRosterTeam.Tag}]?", "Remove", "Cancel")) return;

        var (ok, err) = await _api.RemoveTeamMemberAsync(_selectedRosterTeam.Id, member.Id);
        if (!ok)
        {
            await DisplayAlertAsync("Error", err ?? "Could not remove member.", "OK");
            return;
        }
        await LoadAsync();
        await LoadRosterAsync();
    }
}
