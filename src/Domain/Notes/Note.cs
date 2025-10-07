using SharedKernel;

namespace Domain.Notes;

public sealed class Note : Entity
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public List<string> Tags { get; set; } = [];

    public static Note Create(Guid userId, string title, string content, string category, List<string>? tags = null)
    {
        var note = new Note
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Title = title,
            Content = content,
            Category = category,
            CreatedAt = DateTime.UtcNow,
            Tags = tags ?? []
        };

        note.Raise(new NoteCreatedDomainEvent(note.Id, userId));
        return note;
    }

    public void Update(string title, string content, string category, List<string>? tags = null)
    {
        Title = title;
        Content = content;
        Category = category;
        Tags = tags ?? Tags;
        UpdatedAt = DateTime.UtcNow;

        Raise(new NoteUpdatedDomainEvent(Id, UserId));
    }
}