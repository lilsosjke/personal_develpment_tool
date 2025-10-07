namespace Domain.UnitTests.Notes;

public class NoteTests
{
    [Fact]
    public void Create_Note_Should_Set_Properties_Correctly()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var title = "Test Note";
        var content = "This is test content";
        var category = "Personal";
        var tags = new List<string> { "test", "unit" };

        // Act
        var note = Note.Create(userId, title, content, category, tags);

        // Assert
        note.Id.ShouldNotBe(Guid.Empty);
        note.UserId.ShouldBe(userId);
        note.Title.ShouldBe(title);
        note.Content.ShouldBe(content);
        note.Category.ShouldBe(category);
        note.Tags.ShouldBe(tags);
        note.CreatedAt.ShouldBeInRange(DateTime.UtcNow.AddSeconds(-1), DateTime.UtcNow.AddSeconds(1));
        note.UpdatedAt.ShouldBeNull();
    }

    [Fact]
    public void Create_Note_Should_Raise_NoteCreatedDomainEvent()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var title = "Test Note";
        var content = "This is test content";
        var category = "Personal";
        var tags = new List<string> { "test" };

        // Act
        var note = Note.Create(userId, title, content, category, tags);

        // Assert
        note.DomainEvents.ShouldHaveSingleItem();
        var domainEvent = note.DomainEvents.First();
        domainEvent.ShouldBeOfType<NoteCreatedDomainEvent>();

        var noteCreatedEvent = (NoteCreatedDomainEvent)domainEvent;
        noteCreatedEvent.NoteId.ShouldBe(note.Id);
        noteCreatedEvent.UserId.ShouldBe(userId);
    }

    [Fact]
    public void Update_Note_Should_Update_Properties_And_Set_UpdatedAt()
    {
        // Arrange
        var note = Note.Create(Guid.NewGuid(), "Original Title", "Original Content", "Personal", new List<string>());
        var newTitle = "Updated Title";
        var newContent = "Updated Content";
        var newCategory = "Work";
        var newTags = new List<string> { "updated", "test" };

        // Act
        note.Update(newTitle, newContent, newCategory, newTags);

        // Assert
        note.Title.ShouldBe(newTitle);
        note.Content.ShouldBe(newContent);
        note.Category.ShouldBe(newCategory);
        note.Tags.ShouldBe(newTags);
        note.UpdatedAt.ShouldNotBeNull();
        note.UpdatedAt.ShouldBeInRange(DateTime.UtcNow.AddSeconds(-1), DateTime.UtcNow.AddSeconds(1));
    }

    [Fact]
    public void Update_Note_Should_Raise_NoteUpdatedDomainEvent()
    {
        // Arrange
        var note = Note.Create(Guid.NewGuid(), "Original Title", "Original Content", "Personal", new List<string>());
        note.ClearDomainEvents(); // Clear the creation event

        // Act
        note.Update("Updated Title", "Updated Content", "Work", new List<string> { "updated" });

        // Assert
        note.DomainEvents.ShouldHaveSingleItem();
        var domainEvent = note.DomainEvents.First();
        domainEvent.ShouldBeOfType<NoteUpdatedDomainEvent>();

        var noteUpdatedEvent = (NoteUpdatedDomainEvent)domainEvent;
        noteUpdatedEvent.NoteId.ShouldBe(note.Id);
        noteUpdatedEvent.UserId.ShouldBe(note.UserId);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_Note_With_Invalid_Title_Should_Still_Create_Note(string invalidTitle)
    {
        // Arrange
        var userId = Guid.NewGuid();
        var content = "Valid content";
        var category = "Personal";
        var tags = new List<string>();

        // Act
        var note = Note.Create(userId, invalidTitle, content, category, tags);

        // Assert
        note.ShouldNotBeNull();
        note.Title.ShouldBe(invalidTitle ?? string.Empty);
    }

    [Fact]
    public void Create_Note_With_Empty_UserId_Should_Still_Create_Note()
    {
        // Arrange
        var userId = Guid.Empty;
        var title = "Valid title";
        var content = "Valid content";
        var category = "Personal";
        var tags = new List<string>();

        // Act
        var note = Note.Create(userId, title, content, category, tags);

        // Assert
        note.ShouldNotBeNull();
        note.UserId.ShouldBe(userId);
    }

    [Fact]
    public void Create_Note_With_Null_Tags_Should_Initialize_Empty_List()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var title = "Test Note";
        var content = "Test content";
        var category = "Personal";

        // Act
        var note = Note.Create(userId, title, content, category, null);

        // Assert
        note.Tags.ShouldNotBeNull();
        note.Tags.ShouldBeEmpty();
    }
}