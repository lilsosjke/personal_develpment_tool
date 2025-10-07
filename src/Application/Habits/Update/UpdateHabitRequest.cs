using System.ComponentModel.DataAnnotations;
using Domain.Habits;

namespace Application.Habits.Update;

public sealed class UpdateHabitRequest
{
    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string Description { get; set; } = string.Empty;

    [Required]
    public HabitFrequency Frequency { get; set; }
}