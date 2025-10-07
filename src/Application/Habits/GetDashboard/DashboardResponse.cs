using Application.Habits.Get;
using Application.Notes.Get;

namespace Application.Habits.GetDashboard;

public sealed class DashboardResponse
{
    public List<NoteResponse> RecentNotes { get; set; } = [];
    public List<HabitResponse> TodaysHabits { get; set; } = [];
    public DashboardStatsResponse OverallStats { get; set; } = new();
}

public sealed class DashboardStatsResponse
{
    public int TotalActiveHabits { get; set; }
    public int HabitsCompletedToday { get; set; }
    public double OverallCompletionRate { get; set; }
    public int TotalNotes { get; set; }
    public int NotesCreatedThisWeek { get; set; }
    public int CurrentStreakCount { get; set; }
    public string LongestStreakHabit { get; set; } = string.Empty;
    public int LongestStreakDays { get; set; }
}