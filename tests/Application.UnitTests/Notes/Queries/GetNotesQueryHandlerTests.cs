using Application.Notes.Get;

namespace Application.UnitTests.Notes.Queries;

public class GetNotesQueryHandlerTests : TestBase
{
    [Fact]
    public async Task Handle_ValidQuery_Should_Return_Success()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var note1 = Note.Create(userId, "Note 1", "Content 1", "Personal", new List<string>());
        var note2 = Note.Create(userId, "Note 2", "Content 2", "Work", new List<string>());
        var otherUserNote = Note.Create(Guid.NewGuid(), "Other Note", "Other Content", "Personal", new List<string>());

        var context = CreateDbContext();
        var userContext = CreateUserContext(userId);

        // Setup notes exist
        context.Notes.Returns(new[] { note1, note2, otherUserNote }.AsQueryable());

        var handler = new GetNotesQueryHandler(context, userContext);
        var query = new GetNotesQuery(userId, 1, 10, null);

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Notes.Count.ShouldBe(2);
        result.Value.Notes.ShouldAllBe(n => n.Title.StartsWith("Note"));
        result.Value.TotalCount.ShouldBe(2);
        result.Value.Page.ShouldBe(1);
        result.Value.PageSize.ShouldBe(10);
    }

    [Fact]
    public async Task Handle_UnauthorizedUser_Should_Return_Failure()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var differentUserId = Guid.NewGuid();
        var context = CreateDbContext();
        var userContext = CreateUserContext(differentUserId);

        var handler = new GetNotesQueryHandler(context, userContext);
        var query = new GetNotesQuery(userId, 1, 10, null);

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Users.Unauthorized");
    }

    [Fact]
    public async Task Handle_WithCategoryFilter_Should_Return_FilteredResults()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var personalNote = Note.Create(userId, "Personal Note", "Content", "Personal", new List<string>());
        var workNote = Note.Create(userId, "Work Note", "Content", "Work", new List<string>());

        var context = CreateDbContext();
        var userContext = CreateUserContext(userId);

        // Setup notes exist
        context.Notes.Returns(new[] { personalNote, workNote }.AsQueryable());

        var handler = new GetNotesQueryHandler(context, userContext);
        var query = new GetNotesQuery(userId, 1, 10, "Personal");

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Notes.Count.ShouldBe(1);
        result.Value.Notes.First().Title.ShouldBe("Personal Note");
    }

    [Fact]
    public async Task Handle_WithPagination_Should_Return_PagedResults()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var notes = new List<Note>();
        for (int i = 1; i <= 15; i++)
        {
            notes.Add(Note.Create(userId, $"Note {i}", $"Content {i}", "Personal", new List<string>()));
        }

        var context = CreateDbContext();
        var userContext = CreateUserContext(userId);

        // Setup notes exist
        context.Notes.Returns(notes.AsQueryable());

        var handler = new GetNotesQueryHandler(context, userContext);
        var query = new GetNotesQuery(userId, 2, 5, null);

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Notes.Count.ShouldBe(5);
        result.Value.TotalCount.ShouldBe(15);
        result.Value.Page.ShouldBe(2);
        result.Value.PageSize.ShouldBe(5);
        result.Value.TotalPages.ShouldBe(3);
    }
}