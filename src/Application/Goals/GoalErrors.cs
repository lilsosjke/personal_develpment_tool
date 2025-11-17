using SharedKernel;

namespace Application.Goals;

public static class GoalErrors
{
    public static Error NotFound(Guid goalId) => Error.NotFound(
        "Goal.NotFound",
        $"Goal with ID {goalId} was not found");

    public static Error InvalidTitle => Error.Validation(
        "Goal.InvalidTitle",
        "Goal title must be between 1 and 200 characters");

    public static Error Unauthorized => Error.Failure(
        "Goal.Unauthorized",
        "You don't have permission to access this goal");
}
