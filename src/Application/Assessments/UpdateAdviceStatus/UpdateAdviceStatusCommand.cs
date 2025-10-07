using Application.Abstractions.Messaging;
using Domain.Assessments;

namespace Application.Assessments.UpdateAdviceStatus;

public sealed class UpdateAdviceStatusCommand : ICommand
{
    public Guid AdviceId { get; set; }
    public Guid UserId { get; set; }
    public AdviceStatus Status { get; set; }
    public string? CompletionNotes { get; set; }
}