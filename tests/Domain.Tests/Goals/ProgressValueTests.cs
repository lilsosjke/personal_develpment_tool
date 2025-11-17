using Domain.Goals;

namespace Domain.Tests.Goals;

public sealed class ProgressValueTests
{
    [Fact]
    public void CreateBoolean_Should_ReturnSuccess_WhenIsCompletedIsTrue()
    {
        // Act
        var result = ProgressValue.CreateBoolean(true);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Type.ShouldBe(ProgressType.Boolean);
        result.Value.IsCompleted.ShouldBe(true);
        result.Value.PercentageCompleted.ShouldBeNull();
    }

    [Fact]
    public void CreateBoolean_Should_ReturnSuccess_WhenIsCompletedIsFalse()
    {
        // Act
        var result = ProgressValue.CreateBoolean(false);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Type.ShouldBe(ProgressType.Boolean);
        result.Value.IsCompleted.ShouldBe(false);
        result.Value.PercentageCompleted.ShouldBeNull();
    }

    [Fact]
    public void CreatePercentage_Should_ReturnSuccess_WhenPercentageIsValid()
    {
        // Arrange
        var percentage = 75;

        // Act
        var result = ProgressValue.CreatePercentage(percentage);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Type.ShouldBe(ProgressType.Percentage);
        result.Value.PercentageCompleted.ShouldBe(percentage);
        result.Value.IsCompleted.ShouldBeNull();
    }

    [Fact]
    public void CreatePercentage_Should_ReturnSuccess_WhenPercentageIsZero()
    {
        // Act
        var result = ProgressValue.CreatePercentage(0);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.PercentageCompleted.ShouldBe(0);
    }

    [Fact]
    public void CreatePercentage_Should_ReturnSuccess_WhenPercentageIs100()
    {
        // Act
        var result = ProgressValue.CreatePercentage(100);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.PercentageCompleted.ShouldBe(100);
    }

    [Fact]
    public void CreatePercentage_Should_ReturnFailure_WhenPercentageIsNegative()
    {
        // Act
        var result = ProgressValue.CreatePercentage(-1);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("ProgressValue.InvalidPercentage");
    }

    [Fact]
    public void CreatePercentage_Should_ReturnFailure_WhenPercentageExceeds100()
    {
        // Act
        var result = ProgressValue.CreatePercentage(101);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("ProgressValue.InvalidPercentage");
    }

    [Theory]
    [InlineData(-100)]
    [InlineData(-50)]
    [InlineData(150)]
    [InlineData(200)]
    public void CreatePercentage_Should_ReturnFailure_WhenPercentageIsOutOfRange(int percentage)
    {
        // Act
        var result = ProgressValue.CreatePercentage(percentage);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("ProgressValue.InvalidPercentage");
    }
}
