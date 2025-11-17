using SharedKernel;

namespace Domain.Goals;

public sealed class ProgressValue : ValueObject
{
    public ProgressType Type { get; private set; }
    public bool? IsCompleted { get; private set; }
    public int? PercentageCompleted { get; private set; }

    private ProgressValue(ProgressType type, bool? isCompleted, int? percentageCompleted)
    {
        Type = type;
        IsCompleted = isCompleted;
        PercentageCompleted = percentageCompleted;
    }

    public static Result<ProgressValue> CreateBoolean(bool isCompleted)
    {
        return Result.Success(new ProgressValue(ProgressType.Boolean, isCompleted, null));
    }

    public static Result<ProgressValue> CreatePercentage(int percentage)
    {
        if (percentage < 0 || percentage > 100)
        {
            return Result.Failure<ProgressValue>(
                Error.Failure("ProgressValue.InvalidPercentage", "Percentage must be between 0 and 100"));
        }

        return Result.Success(new ProgressValue(ProgressType.Percentage, null, percentage));
    }

    protected override IEnumerable<object?> GetAtomicValues()
    {
        yield return Type;
        yield return IsCompleted;
        yield return PercentageCompleted;
    }
}
