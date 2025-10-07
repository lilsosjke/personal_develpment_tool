using System.ComponentModel.DataAnnotations;

namespace Application.Habits.Complete;

public sealed class CompleteHabitRequest
{
    [StringLength(500)]
    public string? Notes { get; set; }
}