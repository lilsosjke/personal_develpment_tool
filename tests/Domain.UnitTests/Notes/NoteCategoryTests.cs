namespace Domain.UnitTests.Notes;

public class NoteCategoryTests
{
    [Theory]
    [InlineData("Personal")]
    [InlineData("Work")]
    [InlineData("Learning")]
    [InlineData("Ideas")]
    public void IsValid_With_Valid_Categories_Should_Return_True(string category)
    {
        // Act
        var result = NoteCategory.IsValid(category);

        // Assert
        result.ShouldBeTrue();
    }

    [Theory]
    [InlineData("personal")]
    [InlineData("WORK")]
    [InlineData("learning")]
    [InlineData("IDEAS")]
    public void IsValid_With_Different_Casing_Should_Return_True(string category)
    {
        // Act
        var result = NoteCategory.IsValid(category);

        // Assert
        result.ShouldBeTrue();
    }

    [Theory]
    [InlineData("Invalid")]
    [InlineData("Random")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void IsValid_With_Invalid_Categories_Should_Return_False(string category)
    {
        // Act
        var result = NoteCategory.IsValid(category);

        // Assert
        result.ShouldBeFalse();
    }

    [Fact]
    public void All_Categories_Should_Contain_Four_Items()
    {
        // Act & Assert
        NoteCategory.All.Count.ShouldBe(4);
        NoteCategory.All.ShouldContain(NoteCategory.Personal);
        NoteCategory.All.ShouldContain(NoteCategory.Work);
        NoteCategory.All.ShouldContain(NoteCategory.Learning);
        NoteCategory.All.ShouldContain(NoteCategory.Ideas);
    }

    [Fact]
    public void Predefined_Categories_Should_Have_Correct_Values()
    {
        // Assert
        NoteCategory.Personal.Value.ShouldBe("Personal");
        NoteCategory.Work.Value.ShouldBe("Work");
        NoteCategory.Learning.Value.ShouldBe("Learning");
        NoteCategory.Ideas.Value.ShouldBe("Ideas");
    }

    [Fact]
    public void Implicit_Conversion_From_String_Should_Work()
    {
        // Act
        NoteCategory category = "Personal";

        // Assert
        category.Value.ShouldBe("Personal");
    }

    [Fact]
    public void Implicit_Conversion_To_String_Should_Work()
    {
        // Arrange
        var category = NoteCategory.Personal;

        // Act
        string categoryString = category;

        // Assert
        categoryString.ShouldBe("Personal");
    }

    [Fact]
    public void Record_Equality_Should_Work_Correctly()
    {
        // Arrange
        var category1 = new NoteCategory("Personal");
        var category2 = new NoteCategory("Personal");
        var category3 = new NoteCategory("Work");

        // Assert
        category1.ShouldBe(category2);
        category1.ShouldNotBe(category3);
        category1.Equals(category2).ShouldBeTrue();
        category1.Equals(category3).ShouldBeFalse();
    }
}