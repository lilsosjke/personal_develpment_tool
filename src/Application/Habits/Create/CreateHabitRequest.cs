using System.ComponentModel.DataAnnotations;
using Domain.Habits;

namespace Application.Habits.Create;

public sealed class CreateHabitRequest
{
    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string Description { get; set; } = string.Empty;

    [Required]
    public HabitFrequency Frequency { get; set; }

    public DateTime? StartDate { get; set; }
}