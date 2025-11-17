using SharedKernel;

namespace Application.Progress;

public static class ProgressLogErrors
{
    public static Error InvalidDate => Error.Validation(
        "ProgressLog.InvalidDate",
        "Progress log date cannot be in the future");

    public static Error InvalidPercentage => Error.Validation(
        "ProgressLog.InvalidPercentage",
        "Percentage must be between 0 and 100");

    public static Error MissingValue => Error.Validation(
        "ProgressLog.MissingValue",
        "Either boolean completion or percentage must be provided");
}
