namespace EsportsArena.Shared;

public enum UserRole
{
    Player = 0,
    Captain = 1,
    Organizer = 2,
    Worker = 3
}

public enum TournamentStatus
{
    Upcoming = 0,
    Ongoing = 1,
    Completed = 2
}

public enum MatchStatus
{
    Scheduled = 0,
    Live = 1,
    Completed = 2
}

public enum StationStatus
{
    Available = 0,
    Maintenance = 1,
    Reserved = 2
}

public enum BookingStatus
{
    Pending = 0,
    Confirmed = 1,
    CheckedIn = 2,
    Cancelled = 3
}

public enum GearCondition
{
    Excellent = 0,
    Good = 1,
    NeedsRepair = 2
}

public enum LoanStatus
{
    Active = 0,
    Returned = 1,
    Overdue = 2
}

public enum MaintenanceStatus
{
    Open = 0,
    InProgress = 1,
    Resolved = 2
}

public enum ShiftApprovalStatus
{
    Pending = 0,
    Approved = 1,
    Rejected = 2
}

public enum ApprovalStatus
{
    Pending = 0,
    Approved = 1,
    Rejected = 2
}
