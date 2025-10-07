namespace Application.UnitTests;

public abstract class TestBase
{
    protected static IApplicationDbContext CreateDbContext()
    {
        var context = Substitute.For<IApplicationDbContext>();

        // Setup DbSets as queryable collections
        var users = new List<User>().AsQueryable();
        var notes = new List<Note>().AsQueryable();
        var habits = new List<Habit>().AsQueryable();
        var habitEntries = new List<HabitEntry>().AsQueryable();
        var weeklyAssessments = new List<WeeklyAssessment>().AsQueryable();
        var conversationMessages = new List<ConversationMessage>().AsQueryable();
        var assessmentAnalyses = new List<AssessmentAnalysis>().AsQueryable();
        var generatedAdvice = new List<GeneratedAdvice>().AsQueryable();

        var usersDbSet = Substitute.For<DbSet<User>, IQueryable<User>>();
        ((IQueryable<User>)usersDbSet).Provider.Returns(users.Provider);
        ((IQueryable<User>)usersDbSet).Expression.Returns(users.Expression);
        ((IQueryable<User>)usersDbSet).ElementType.Returns(users.ElementType);
        ((IQueryable<User>)usersDbSet).GetEnumerator().Returns(users.GetEnumerator());

        var notesDbSet = Substitute.For<DbSet<Note>, IQueryable<Note>>();
        ((IQueryable<Note>)notesDbSet).Provider.Returns(notes.Provider);
        ((IQueryable<Note>)notesDbSet).Expression.Returns(notes.Expression);
        ((IQueryable<Note>)notesDbSet).ElementType.Returns(notes.ElementType);
        ((IQueryable<Note>)notesDbSet).GetEnumerator().Returns(notes.GetEnumerator());

        var habitsDbSet = Substitute.For<DbSet<Habit>, IQueryable<Habit>>();
        ((IQueryable<Habit>)habitsDbSet).Provider.Returns(habits.Provider);
        ((IQueryable<Habit>)habitsDbSet).Expression.Returns(habits.Expression);
        ((IQueryable<Habit>)habitsDbSet).ElementType.Returns(habits.ElementType);
        ((IQueryable<Habit>)habitsDbSet).GetEnumerator().Returns(habits.GetEnumerator());

        var habitEntriesDbSet = Substitute.For<DbSet<HabitEntry>, IQueryable<HabitEntry>>();
        ((IQueryable<HabitEntry>)habitEntriesDbSet).Provider.Returns(habitEntries.Provider);
        ((IQueryable<HabitEntry>)habitEntriesDbSet).Expression.Returns(habitEntries.Expression);
        ((IQueryable<HabitEntry>)habitEntriesDbSet).ElementType.Returns(habitEntries.ElementType);
        ((IQueryable<HabitEntry>)habitEntriesDbSet).GetEnumerator().Returns(habitEntries.GetEnumerator());

        var weeklyAssessmentsDbSet = Substitute.For<DbSet<WeeklyAssessment>, IQueryable<WeeklyAssessment>>();
        ((IQueryable<WeeklyAssessment>)weeklyAssessmentsDbSet).Provider.Returns(weeklyAssessments.Provider);
        ((IQueryable<WeeklyAssessment>)weeklyAssessmentsDbSet).Expression.Returns(weeklyAssessments.Expression);
        ((IQueryable<WeeklyAssessment>)weeklyAssessmentsDbSet).ElementType.Returns(weeklyAssessments.ElementType);
        ((IQueryable<WeeklyAssessment>)weeklyAssessmentsDbSet).GetEnumerator().Returns(weeklyAssessments.GetEnumerator());

        var conversationMessagesDbSet = Substitute.For<DbSet<ConversationMessage>, IQueryable<ConversationMessage>>();
        ((IQueryable<ConversationMessage>)conversationMessagesDbSet).Provider.Returns(conversationMessages.Provider);
        ((IQueryable<ConversationMessage>)conversationMessagesDbSet).Expression.Returns(conversationMessages.Expression);
        ((IQueryable<ConversationMessage>)conversationMessagesDbSet).ElementType.Returns(conversationMessages.ElementType);
        ((IQueryable<ConversationMessage>)conversationMessagesDbSet).GetEnumerator().Returns(conversationMessages.GetEnumerator());

        var assessmentAnalysesDbSet = Substitute.For<DbSet<AssessmentAnalysis>, IQueryable<AssessmentAnalysis>>();
        ((IQueryable<AssessmentAnalysis>)assessmentAnalysesDbSet).Provider.Returns(assessmentAnalyses.Provider);
        ((IQueryable<AssessmentAnalysis>)assessmentAnalysesDbSet).Expression.Returns(assessmentAnalyses.Expression);
        ((IQueryable<AssessmentAnalysis>)assessmentAnalysesDbSet).ElementType.Returns(assessmentAnalyses.ElementType);
        ((IQueryable<AssessmentAnalysis>)assessmentAnalysesDbSet).GetEnumerator().Returns(assessmentAnalyses.GetEnumerator());

        var generatedAdviceDbSet = Substitute.For<DbSet<GeneratedAdvice>, IQueryable<GeneratedAdvice>>();
        ((IQueryable<GeneratedAdvice>)generatedAdviceDbSet).Provider.Returns(generatedAdvice.Provider);
        ((IQueryable<GeneratedAdvice>)generatedAdviceDbSet).Expression.Returns(generatedAdvice.Expression);
        ((IQueryable<GeneratedAdvice>)generatedAdviceDbSet).ElementType.Returns(generatedAdvice.ElementType);
        ((IQueryable<GeneratedAdvice>)generatedAdviceDbSet).GetEnumerator().Returns(generatedAdvice.GetEnumerator());

        context.Users.Returns(usersDbSet);
        context.Notes.Returns(notesDbSet);
        context.Habits.Returns(habitsDbSet);
        context.HabitEntries.Returns(habitEntriesDbSet);
        context.WeeklyAssessments.Returns(weeklyAssessmentsDbSet);
        context.ConversationMessages.Returns(conversationMessagesDbSet);
        context.AssessmentAnalyses.Returns(assessmentAnalysesDbSet);
        context.GeneratedAdvice.Returns(generatedAdviceDbSet);

        return context;
    }

    protected static IUserContext CreateUserContext(Guid userId)
    {
        var userContext = Substitute.For<IUserContext>();
        userContext.UserId.Returns(userId);
        return userContext;
    }

    protected static User CreateUser(Guid? userId = null)
    {
        return new User
        {
            Id = userId ?? Guid.NewGuid(),
            Email = "test@example.com",
            FirstName = "Test",
            LastName = "User"
        };
    }
}