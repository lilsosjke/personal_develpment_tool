using Application.Notes.Create;
using FluentValidation.TestHelper;

namespace Application.UnitTests.Notes.Validators;

public class CreateNoteCommandValidatorTests
{
    private readonly CreateNoteCommandValidator _validator = new();

    [Fact]
    public void Validate_ValidCommand_Should_Pass()
    {
        // Arrange
        var command = new CreateNoteCommand
        {
            UserId = Guid.NewGuid(),
            Title = "Valid Title",
            Content = "Valid Content",
            Category = "Personal",
            Tags = new List<string> { "tag1", "tag2" }
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_EmptyUserId_Should_Fail()
    {
        // Arrange
        var command = new CreateNoteCommand
        {
            UserId = Guid.Empty,
            Title = "Valid Title",
            Content = "Valid Content",
            Category = "Personal"
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(c => c.UserId);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Validate_InvalidTitle_Should_Fail(string title)
    {
        // Arrange
        var command = new CreateNoteCommand
        {
            UserId = Guid.NewGuid(),
            Title = title,
            Content = "Valid Content",
            Category = "Personal"
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(c => c.Title);
    }

    [Fact]
    public void Validate_TitleTooLong_Should_Fail()
    {
        // Arrange
        var command = new CreateNoteCommand
        {
            UserId = Guid.NewGuid(),
            Title = new string('a', 201), // 201 characters
            Content = "Valid Content",
            Category = "Personal"
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(c => c.Title);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Validate_InvalidContent_Should_Fail(string content)
    {
        // Arrange
        var command = new CreateNoteCommand
        {
            UserId = Guid.NewGuid(),
            Title = "Valid Title",
            Content = content,
            Category = "Personal"
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(c => c.Content);
    }

    [Theory]
    [InlineData("Personal")]
    [InlineData("Work")]
    [InlineData("Learning")]
    [InlineData("Ideas")]
    public void Validate_ValidCategory_Should_Pass(string category)
    {
        // Arrange
        var command = new CreateNoteCommand
        {
            UserId = Guid.NewGuid(),
            Title = "Valid Title",
            Content = "Valid Content",
            Category = category
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldNotHaveValidationErrorFor(c => c.Category);
    }

    [Theory]
    [InlineData("InvalidCategory")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Validate_InvalidCategory_Should_Fail(string category)
    {
        // Arrange
        var command = new CreateNoteCommand
        {
            UserId = Guid.NewGuid(),
            Title = "Valid Title",
            Content = "Valid Content",
            Category = category
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(c => c.Category);
    }

    [Fact]
    public void Validate_TooManyTags_Should_Fail()
    {
        // Arrange
        var command = new CreateNoteCommand
        {
            UserId = Guid.NewGuid(),
            Title = "Valid Title",
            Content = "Valid Content",
            Category = "Personal",
            Tags = Enumerable.Range(1, 11).Select(i => $"tag{i}").ToList() // 11 tags
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(c => c.Tags);
    }

    [Fact]
    public void Validate_ExactlyTenTags_Should_Pass()
    {
        // Arrange
        var command = new CreateNoteCommand
        {
            UserId = Guid.NewGuid(),
            Title = "Valid Title",
            Content = "Valid Content",
            Category = "Personal",
            Tags = Enumerable.Range(1, 10).Select(i => $"tag{i}").ToList() // 10 tags
        };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldNotHaveValidationErrorFor(c => c.Tags);
    }
}