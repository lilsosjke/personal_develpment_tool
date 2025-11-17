using SharedKernel;

namespace Domain.SelfChecks;

public static class SelfCheckErrors
{
    public static Error DuplicateEntry => Error.Conflict(
        "SelfCheck.DuplicateEntry",
        "A self-check entry already exists for this date");

    public static Error InvalidNotes => Error.Failure(
        "SelfCheck.InvalidNotes",
        "Notes cannot exceed 500 characters");
}
