using Application.Notes.Update;

namespace Application.UnitTests.Notes.Commands;

public class UpdateNoteCommandHandlerTests : TestBase
{
    [Fact]
    public async Task Handle_ValidCommand_Should_Return_Success()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var noteId = Guid.NewGuid();
        var note = Note.Create(userId, "Original Title", "Original Content", "Personal", new List<string>());
        note.Id = noteId;

        var context = CreateDbContext();
        var userContext = CreateUserContext(userId);

        // Setup note exists
        context.Notes.Returns(new[] { note }.AsQueryable());

        var handler = new UpdateNoteCommandHandler(context, userContext);
        var command = new UpdateNoteCommand
        {
            NoteId = noteId,
            UserId = userId,
            Title = "Updated Title",
            Content = "Updated Content",
            Category = "Work",
            Tags = new List<string> { "updated" }
        };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        note.Title.ShouldBe("Updated Title");
        note.Content.ShouldBe("Updated Content");
        note.Category.ShouldBe("Work");
        note.Tags.ShouldBe(new List<string> { "updated" });
        await context.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_UnauthorizedUser_Should_Return_Failure()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var differentUserId = Guid.NewGuid();
        var noteId = Guid.NewGuid();
        var context = CreateDbContext();
        var userContext = CreateUserContext(differentUserId);

        var handler = new UpdateNoteCommandHandler(context, userContext);
        var command = new UpdateNoteCommand
        {
            NoteId = noteId,
            UserId = userId,
            Title = "Updated Title",
            Content = "Updated Content",
            Category = "Work",
            Tags = new List<string>()
        };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Users.Unauthorized");
        await context.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_NoteNotFound_Should_Return_Failure()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var noteId = Guid.NewGuid();
        var context = CreateDbContext();
        var userContext = CreateUserContext(userId);

        // Setup note does not exist
        context.Notes.Returns(new Note[0].AsQueryable());

        var handler = new UpdateNoteCommandHandler(context, userContext);
        var command = new UpdateNoteCommand
        {
            NoteId = noteId,
            UserId = userId,
            Title = "Updated Title",
            Content = "Updated Content",
            Category = "Work",
            Tags = new List<string>()
        };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Notes.NotFound");
        await context.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_InvalidCategory_Should_Return_Failure()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var noteId = Guid.NewGuid();
        var note = Note.Create(userId, "Original Title", "Original Content", "Personal", new List<string>());
        note.Id = noteId;

        var context = CreateDbContext();
        var userContext = CreateUserContext(userId);

        // Setup note exists
        context.Notes.Returns(new[] { note }.AsQueryable());

        var handler = new UpdateNoteCommandHandler(context, userContext);
        var command = new UpdateNoteCommand
        {
            NoteId = noteId,
            UserId = userId,
            Title = "Updated Title",
            Content = "Updated Content",
            Category = "InvalidCategory",
            Tags = new List<string>()
        };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Notes.InvalidCategory");
        await context.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}