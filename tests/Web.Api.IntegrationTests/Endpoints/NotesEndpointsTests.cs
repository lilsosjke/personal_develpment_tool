using System.Text.Json;

namespace Web.Api.IntegrationTests.Endpoints;

public class NotesEndpointsTests : IntegrationTestBase
{
    public NotesEndpointsTests(WebApplicationFactory<Program> factory) : base(factory)
    {
    }

    [Fact]
    public async Task POST_Notes_Should_Create_Note()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        var request = new
        {
            UserId = userId,
            Title = "Integration Test Note",
            Content = "This is a test note created during integration testing",
            Category = "Personal",
            Tags = new[] { "test", "integration" }
        };

        // Act
        var response = await Client.PostAsJsonAsync("/notes", request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var content = await response.Content.ReadAsStringAsync();
        var noteId = JsonSerializer.Deserialize<Guid>(content);
        noteId.ShouldNotBe(Guid.Empty);

        // Verify note was created in database
        var createdNote = await DbContext.Notes.FindAsync(noteId);
        createdNote.ShouldNotBeNull();
        createdNote.Title.ShouldBe("Integration Test Note");
        createdNote.Content.ShouldBe("This is a test note created during integration testing");
        createdNote.Category.ShouldBe("Personal");
        createdNote.Tags.ShouldBe(new List<string> { "test", "integration" });
    }

    [Fact]
    public async Task GET_Notes_Should_Return_User_Notes()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        // Create test notes
        var note1 = Domain.Notes.Note.Create(userId, "Note 1", "Content 1", "Personal", new List<string> { "tag1" });
        var note2 = Domain.Notes.Note.Create(userId, "Note 2", "Content 2", "Work", new List<string> { "tag2" });

        DbContext.Notes.AddRange(note1, note2);
        await DbContext.SaveChangesAsync();

        // Act
        var response = await Client.GetAsync($"/notes?userId={userId}&page=1&pageSize=10");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var content = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<JsonElement>(content);

        var notes = result.GetProperty("notes").EnumerateArray().ToList();
        notes.Count.ShouldBe(2);

        var totalCount = result.GetProperty("totalCount").GetInt32();
        totalCount.ShouldBe(2);
    }

    [Fact]
    public async Task GET_Notes_ById_Should_Return_Specific_Note()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        var note = Domain.Notes.Note.Create(userId, "Specific Note", "Specific Content", "Learning", new List<string> { "specific" });
        DbContext.Notes.Add(note);
        await DbContext.SaveChangesAsync();

        // Act
        var response = await Client.GetAsync($"/notes/{note.Id}?userId={userId}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var content = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<JsonElement>(content);

        result.GetProperty("title").GetString().ShouldBe("Specific Note");
        result.GetProperty("content").GetString().ShouldBe("Specific Content");
        result.GetProperty("category").GetString().ShouldBe("Learning");
    }

    [Fact]
    public async Task PUT_Notes_Should_Update_Note()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        var note = Domain.Notes.Note.Create(userId, "Original Title", "Original Content", "Personal", new List<string>());
        DbContext.Notes.Add(note);
        await DbContext.SaveChangesAsync();

        var updateRequest = new
        {
            UserId = userId,
            Title = "Updated Title",
            Content = "Updated Content",
            Category = "Work",
            Tags = new[] { "updated" }
        };

        // Act
        var response = await Client.PutAsJsonAsync($"/notes/{note.Id}", updateRequest);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        // Verify note was updated in database
        var updatedNote = await DbContext.Notes.FindAsync(note.Id);
        updatedNote.ShouldNotBeNull();
        updatedNote.Title.ShouldBe("Updated Title");
        updatedNote.Content.ShouldBe("Updated Content");
        updatedNote.Category.ShouldBe("Work");
        updatedNote.UpdatedAt.ShouldNotBeNull();
    }

    [Fact]
    public async Task DELETE_Notes_Should_Remove_Note()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        var note = Domain.Notes.Note.Create(userId, "Note to Delete", "Content to Delete", "Personal", new List<string>());
        DbContext.Notes.Add(note);
        await DbContext.SaveChangesAsync();

        // Act
        var response = await Client.DeleteAsync($"/notes/{note.Id}?userId={userId}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        // Verify note was deleted from database
        var deletedNote = await DbContext.Notes.FindAsync(note.Id);
        deletedNote.ShouldBeNull();
    }

    [Fact]
    public async Task GET_Notes_Search_Should_Return_Matching_Notes()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        var note1 = Domain.Notes.Note.Create(userId, "Searchable Note", "This contains searchable content", "Personal", new List<string> { "searchable" });
        var note2 = Domain.Notes.Note.Create(userId, "Other Note", "Different content", "Work", new List<string>());

        DbContext.Notes.AddRange(note1, note2);
        await DbContext.SaveChangesAsync();

        // Act
        var response = await Client.GetAsync($"/notes/search?userId={userId}&searchTerm=searchable&page=1&pageSize=10");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var content = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<JsonElement>(content);

        var notes = result.GetProperty("notes").EnumerateArray().ToList();
        notes.Count.ShouldBe(1);
        notes.First().GetProperty("title").GetString().ShouldBe("Searchable Note");
    }

    [Fact]
    public async Task POST_Notes_Without_Authentication_Should_Return_Unauthorized()
    {
        // Arrange
        var request = new
        {
            UserId = Guid.NewGuid(),
            Title = "Unauthorized Note",
            Content = "This should fail",
            Category = "Personal",
            Tags = new string[0]
        };

        // Act
        var response = await Client.PostAsJsonAsync("/notes", request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task POST_Notes_With_Invalid_Data_Should_Return_BadRequest()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        SetAuthorizationHeader(token);
        var userId = await GetCurrentUserIdAsync();

        var request = new
        {
            UserId = userId,
            Title = "", // Invalid: empty title
            Content = "Valid content",
            Category = "Personal",
            Tags = new string[0]
        };

        // Act
        var response = await Client.PostAsJsonAsync("/notes", request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}