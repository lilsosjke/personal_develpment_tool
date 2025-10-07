using SharedKernel;

namespace Domain.Assessments;

public static class AssessmentErrors
{
    public static Error NotFound(Guid assessmentId) => Error.NotFound(
        "Assessments.NotFound",
        $"The assessment with Id = '{assessmentId}' was not found");

    public static Error AlreadyExists(Guid userId, DateTime weekStartDate) => Error.Conflict(
        "Assessments.AlreadyExists",
        $"An assessment for user '{userId}' already exists for week starting '{weekStartDate:yyyy-MM-dd}'");

    public static Error InvalidStatus(AssessmentStatus currentStatus, AssessmentStatus requiredStatus) => Error.Problem(
        "Assessments.InvalidStatus",
        $"Assessment is in '{currentStatus}' status but '{requiredStatus}' is required for this operation");

    public static Error AssessmentExpired(Guid assessmentId) => Error.Problem(
        "Assessments.Expired",
        $"The assessment with Id = '{assessmentId}' has expired and cannot be modified");

    public static Error AssessmentNotInProgress(Guid assessmentId) => Error.Problem(
        "Assessments.NotInProgress",
        $"The assessment with Id = '{assessmentId}' is not in progress");

    public static Error MessageSequenceInvalid(int expectedSequence, int actualSequence) => Error.Problem(
        "Assessments.MessageSequenceInvalid",
        $"Expected message sequence {expectedSequence} but received {actualSequence}");

    public static Error ConversationNotComplete() => Error.Problem(
        "Assessments.ConversationNotComplete",
        "The conversation must be completed before the assessment can be finalized");

    public static Error NoUserResponses() => Error.Problem(
        "Assessments.NoUserResponses",
        "The assessment contains no user responses to analyze");

    public static readonly Error WeekStartDateInFuture = Error.Problem(
        "Assessments.WeekStartDateInFuture",
        "Week start date cannot be in the future");

    public static readonly Error WeekStartDateTooOld = Error.Problem(
        "Assessments.WeekStartDateTooOld",
        "Week start date cannot be more than 4 weeks in the past");
}