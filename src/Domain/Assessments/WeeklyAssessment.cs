using SharedKernel;

namespace Domain.Assessments;

public sealed class WeeklyAssessment : Entity
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public DateTime WeekStartDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public AssessmentStatus Status { get; set; }
    public List<ConversationMessage> Messages { get; set; } = [];
    public AssessmentAnalysis? Analysis { get; set; }
    public List<GeneratedAdvice> Advice { get; set; } = [];

    public static WeeklyAssessment Create(Guid userId, DateTime weekStartDate)
    {
        var assessment = new WeeklyAssessment
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            WeekStartDate = weekStartDate.Date,
            CreatedAt = DateTime.UtcNow,
            Status = AssessmentStatus.Pending
        };

        assessment.Raise(new WeeklyAssessmentCreatedDomainEvent(assessment.Id, userId, weekStartDate));
        return assessment;
    }

    public void StartAssessment()
    {
        if (Status != AssessmentStatus.Pending)
        {
            throw new InvalidOperationException($"Cannot start assessment in {Status} status");
        }

        Status = AssessmentStatus.InProgress;
        Raise(new WeeklyAssessmentStartedDomainEvent(Id, UserId));
    }

    public void AddMessage(MessageType type, string content, string? questionCategory = null)
    {
        if (Status != AssessmentStatus.InProgress)
        {
            throw new InvalidOperationException($"Cannot add message when assessment is {Status}");
        }

        var message = new ConversationMessage
        {
            Id = Guid.NewGuid(),
            AssessmentId = Id,
            Type = type,
            Content = content,
            Timestamp = DateTime.UtcNow,
            QuestionCategory = questionCategory,
            SequenceNumber = Messages.Count + 1
        };

        Messages.Add(message);
        Raise(new ConversationMessageAddedDomainEvent(Id, UserId, message.Id, type));
    }

    public void CompleteAssessment(AssessmentAnalysis analysis, List<GeneratedAdvice> advice)
    {
        if (Status != AssessmentStatus.InProgress)
        {
            throw new InvalidOperationException($"Cannot complete assessment in {Status} status");
        }

        Status = AssessmentStatus.Completed;
        CompletedAt = DateTime.UtcNow;
        Analysis = analysis;
        Advice = advice;

        Raise(new WeeklyAssessmentCompletedDomainEvent(Id, UserId, analysis.MoodScore));
    }

    public void ExpireAssessment()
    {
        if (Status == AssessmentStatus.Completed)
        {
            return; // Already completed, don't expire
        }

        Status = AssessmentStatus.Expired;
        Raise(new WeeklyAssessmentExpiredDomainEvent(Id, UserId));
    }

    public bool IsExpired()
    {
        DateTime expirationDate = WeekStartDate.AddDays(14); // 2 weeks to complete
        return DateTime.UtcNow.Date > expirationDate && Status != AssessmentStatus.Completed;
    }

    public List<ConversationMessage> GetUserResponses()
    {
        return Messages.Where(m => m.Type == MessageType.UserResponse).ToList();
    }
}