using SharedKernel;

namespace Domain.Habits;

public static class HabitErrors
{
    public static readonly Error NameTooLong = Error.Failure(
        "Habits.NameTooLong",
        "Habit name cannot exceed 100 characters");

    public static readonly Error InvalidFrequency = Error.Failure(
        "Habits.InvalidFrequency",
        "Invalid habit frequency");

    public static Error NotFound(Guid habitId) => Error.NotFound(
        "Habits.NotFound",
        $"The habit with Id = '{habitId}' was not found");

    public static Error AlreadyCompletedToday(Guid habitId) => Error.Conflict(
        "Habits.AlreadyCompletedToday",
        $"The habit with Id = '{habitId}' is already completed today");
}