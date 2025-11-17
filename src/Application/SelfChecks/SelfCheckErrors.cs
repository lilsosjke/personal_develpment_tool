using SharedKernel;

namespace Application.SelfChecks;

public static class SelfCheckErrors
{
    public static Error DuplicateEntry => Error.Conflict(
        "SelfCheck.DuplicateEntry",
        "A self-check entry already exists for this date");
}
