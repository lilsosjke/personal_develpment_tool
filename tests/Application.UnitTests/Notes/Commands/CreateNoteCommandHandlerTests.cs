using Application.Notes.Create;

namespace Application.UnitTests.Notes.Commands;

public class CreateNoteCommandHandlerTests : TestBase
{
    [Fact]
    public async Task Handle_ValidCommand_Should_Return_Success()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var user = CreateUser(userId);
        var context = CreateDbContext();
        var userContext = CreateUserContext(userId);

        // Setup user exists
        context.Users.AsNoTracking()
            .Returns(new[] { user }.AsQueryable());

        var handler = new CreateNoteCommandHandler(context, userContext);
        var command = new CreateNoteCommand
        {
            UserId = userId,
            Title = "Test Note",
            Content = "Test Content",
            Category = "Personal",
            Tags = new List<string> { "test" }
        };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldNotBe(Guid.Empty);
        context.Notes.Received(1).Add(Arg.Any<Note>());
        await context.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_UnauthorizedUser_Should_Return_Failure()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var differentUserId = Guid.NewGuid();
        var context = CreateDbContext();
        var userContext = CreateUserContext(differentUserId);

        var handler = new CreateNoteCommandHandler(context, userContext);
        var command = new CreateNoteCommand
        {
            UserId = userId,
            Title = "Test Note",
            Content = "Test Content",
            Category = "Personal",
            Tags = new List<string>()
        };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Users.Unauthorized");
        context.Notes.DidNotReceive().Add(Arg.Any<Note>());
        await context.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_UserNotFound_Should_Return_Failure()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var context = CreateDbContext();
        var userContext = CreateUserContext(userId);

        // Setup user does not exist
        context.Users.AsNoTracking()
            .Returns(new User[0].AsQueryable());

        var handler = new CreateNoteCommandHandler(context, userContext);
        var command = new CreateNoteCommand
        {
            UserId = userId,
            Title = "Test Note",
            Content = "Test Content",
            Category = "Personal",
            Tags = new List<string>()
        };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Users.NotFound");
        context.Notes.DidNotReceive().Add(Arg.Any<Note>());
        await context.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_InvalidCategory_Should_Return_Failure()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var user = CreateUser(userId);
        var context = CreateDbContext();
        var userContext = CreateUserContext(userId);

        // Setup user exists
        context.Users.AsNoTracking()
            .Returns(new[] { user }.AsQueryable());

        var handler = new CreateNoteCommandHandler(context, userContext);
        var command = new CreateNoteCommand
        {
            UserId = userId,
            Title = "Test Note",
            Content = "Test Content",
            Category = "InvalidCategory",
            Tags = new List<string>()
        };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Notes.InvalidCategory");
        context.Notes.DidNotReceive().Add(Arg.Any<Note>());
        await context.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}