namespace Domain.UnitTests.Assessments;

public class AssessmentAnalysisTests
{
    [Fact]
    public void Create_AssessmentAnalysis_Should_Set_Properties_Correctly()
    {
        // Arrange
        var assessmentId = Guid.NewGuid();
        var moodScore = 7.5;
        var confidenceLevel = 0.85;
        var themes = new List<string> { "exercise", "work", "family" };
        var challenges = new List<IdentifiedChallenge>
        {
            new("Time management issues", ChallengeCategory.TimeManagement, 0.7)
        };
        var achievements = new List<string> { "Completed project", "Started new habit" };
        var sentiment = new SentimentAnalysis(0.6, 0.3, 0.1);

        // Act
        var analysis = AssessmentAnalysis.Create(
            assessmentId, moodScore, confidenceLevel,
            themes, challenges, achievements, sentiment);

        // Assert
        analysis.Id.ShouldNotBe(Guid.Empty);
        analysis.AssessmentId.ShouldBe(assessmentId);
        analysis.MoodScore.ShouldBe(moodScore);
        analysis.ConfidenceLevel.ShouldBe(confidenceLevel);
        analysis.ExtractedThemes.ShouldBe(themes);
        analysis.Challenges.ShouldBe(challenges);
        analysis.Achievements.ShouldBe(achievements);
        analysis.Sentiment.ShouldBe(sentiment);
        analysis.AnalyzedAt.ShouldBeInRange(DateTime.UtcNow.AddSeconds(-1), DateTime.UtcNow.AddSeconds(1));
    }

    [Theory]
    [InlineData(0.5, 1.0)] // Below minimum should be clamped to 1.0
    [InlineData(1.0, 1.0)]
    [InlineData(5.5, 5.5)]
    [InlineData(10.0, 10.0)]
    [InlineData(15.0, 10.0)] // Above maximum should be clamped to 10.0
    public void Create_AssessmentAnalysis_Should_Clamp_MoodScore_To_Valid_Range(double inputScore, double expectedScore)
    {
        // Arrange
        var assessmentId = Guid.NewGuid();

        // Act
        var analysis = AssessmentAnalysis.Create(
            assessmentId, inputScore, 0.5,
            new List<string>(), new List<IdentifiedChallenge>(),
            new List<string>(), new SentimentAnalysis());

        // Assert
        analysis.MoodScore.ShouldBe(expectedScore);
    }

    [Theory]
    [InlineData(-0.5, 0.0)] // Below minimum should be clamped to 0.0
    [InlineData(0.0, 0.0)]
    [InlineData(0.5, 0.5)]
    [InlineData(1.0, 1.0)]
    [InlineData(1.5, 1.0)] // Above maximum should be clamped to 1.0
    public void Create_AssessmentAnalysis_Should_Clamp_ConfidenceLevel_To_Valid_Range(double inputConfidence, double expectedConfidence)
    {
        // Arrange
        var assessmentId = Guid.NewGuid();

        // Act
        var analysis = AssessmentAnalysis.Create(
            assessmentId, 5.0, inputConfidence,
            new List<string>(), new List<IdentifiedChallenge>(),
            new List<string>(), new SentimentAnalysis());

        // Assert
        analysis.ConfidenceLevel.ShouldBe(expectedConfidence);
    }

    [Theory]
    [InlineData(8.0, true)]
    [InlineData(7.0, true)]
    [InlineData(6.9, false)]
    [InlineData(5.0, false)]
    public void IsPositiveMood_Should_Return_Correct_Result(double moodScore, bool expectedResult)
    {
        // Arrange
        var analysis = AssessmentAnalysis.Create(
            Guid.NewGuid(), moodScore, 0.5,
            new List<string>(), new List<IdentifiedChallenge>(),
            new List<string>(), new SentimentAnalysis());

        // Act
        var result = analysis.IsPositiveMood();

        // Assert
        result.ShouldBe(expectedResult);
    }

    [Theory]
    [InlineData(3.0, true)]
    [InlineData(4.0, true)]
    [InlineData(4.1, false)]
    [InlineData(6.0, false)]
    public void IsNegativeMood_Should_Return_Correct_Result(double moodScore, bool expectedResult)
    {
        // Arrange
        var analysis = AssessmentAnalysis.Create(
            Guid.NewGuid(), moodScore, 0.5,
            new List<string>(), new List<IdentifiedChallenge>(),
            new List<string>(), new SentimentAnalysis());

        // Act
        var result = analysis.IsNegativeMood();

        // Assert
        result.ShouldBe(expectedResult);
    }

    [Theory]
    [InlineData(0.8, true)]
    [InlineData(0.7, true)]
    [InlineData(0.69, false)]
    [InlineData(0.5, false)]
    public void HasHighConfidence_Should_Return_Correct_Result(double confidenceLevel, bool expectedResult)
    {
        // Arrange
        var analysis = AssessmentAnalysis.Create(
            Guid.NewGuid(), 5.0, confidenceLevel,
            new List<string>(), new List<IdentifiedChallenge>(),
            new List<string>(), new SentimentAnalysis());

        // Act
        var result = analysis.HasHighConfidence();

        // Assert
        result.ShouldBe(expectedResult);
    }

    [Fact]
    public void HasMajorChallenges_Should_Return_True_When_High_Severity_Challenges_Exist()
    {
        // Arrange
        var challenges = new List<IdentifiedChallenge>
        {
            new("Minor issue", ChallengeCategory.Other, 0.3),
            new("Major problem", ChallengeCategory.TimeManagement, 0.8), // High severity
            new("Another minor issue", ChallengeCategory.Motivation, 0.4)
        };

        var analysis = AssessmentAnalysis.Create(
            Guid.NewGuid(), 5.0, 0.5,
            new List<string>(), challenges,
            new List<string>(), new SentimentAnalysis());

        // Act
        var result = analysis.HasMajorChallenges();

        // Assert
        result.ShouldBeTrue();
    }

    [Fact]
    public void HasMajorChallenges_Should_Return_False_When_No_High_Severity_Challenges_Exist()
    {
        // Arrange
        var challenges = new List<IdentifiedChallenge>
        {
            new("Minor issue", ChallengeCategory.Other, 0.3),
            new("Another minor issue", ChallengeCategory.Motivation, 0.6), // Below 0.7 threshold
            new("Small problem", ChallengeCategory.Health, 0.4)
        };

        var analysis = AssessmentAnalysis.Create(
            Guid.NewGuid(), 5.0, 0.5,
            new List<string>(), challenges,
            new List<string>(), new SentimentAnalysis());

        // Act
        var result = analysis.HasMajorChallenges();

        // Assert
        result.ShouldBeFalse();
    }

    [Fact]
    public void HasMajorChallenges_Should_Return_False_When_No_Challenges_Exist()
    {
        // Arrange
        var analysis = AssessmentAnalysis.Create(
            Guid.NewGuid(), 5.0, 0.5,
            new List<string>(), new List<IdentifiedChallenge>(),
            new List<string>(), new SentimentAnalysis());

        // Act
        var result = analysis.HasMajorChallenges();

        // Assert
        result.ShouldBeFalse();
    }

    [Fact]
    public void Create_AssessmentAnalysis_With_Empty_Collections_Should_Work()
    {
        // Arrange
        var assessmentId = Guid.NewGuid();

        // Act
        var analysis = AssessmentAnalysis.Create(
            assessmentId, 5.0, 0.5,
            new List<string>(),
            new List<IdentifiedChallenge>(),
            new List<string>(),
            new SentimentAnalysis());

        // Assert
        analysis.ExtractedThemes.ShouldBeEmpty();
        analysis.Challenges.ShouldBeEmpty();
        analysis.Achievements.ShouldBeEmpty();
    }

    [Fact]
    public void Create_AssessmentAnalysis_Should_Set_AnalyzedAt_To_Current_Time()
    {
        // Arrange
        var beforeCreation = DateTime.UtcNow;

        // Act
        var analysis = AssessmentAnalysis.Create(
            Guid.NewGuid(), 5.0, 0.5,
            new List<string>(), new List<IdentifiedChallenge>(),
            new List<string>(), new SentimentAnalysis());

        var afterCreation = DateTime.UtcNow;

        // Assert
        analysis.AnalyzedAt.ShouldBeInRange(beforeCreation, afterCreation);
    }
}