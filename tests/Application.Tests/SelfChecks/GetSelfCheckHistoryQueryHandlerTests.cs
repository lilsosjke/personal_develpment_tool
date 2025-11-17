using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.SelfChecks.GetSelfCheckHistory;
using Domain.SelfChecks;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Tests.SelfChecks;

public sealed class GetSelfCheckHistoryQueryHandlerTests
{
    private readonly IApplicationDbContext _context;
    private readonly IUserContext _userContext;
    private readonly GetSelfCheckHistoryQueryHandler _handler;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly DateTime _now = new(2024, 1, 15, 10, 0, 0, DateTimeKind.Utc);

    public GetSelfCheckHistoryQueryHandlerTests()
    {
        _context = Substitute.For<IApplicationDbContext>();
        _userContext = Substitute.For<IUserContext>();

        _userContext.UserId.Returns(_userId);

        _handler = new GetSelfCheckHistoryQueryHandler(_context, _userContext);
    }

    [Fact]
    public async Task Handle_Should_ReturnSelfChecks_WhenUserHasChecks()
    {
        // Arrange
        var selfCheck1 = SelfCheck.Create(_userId, DateTime.Today, MoodLevel.Good,
            MotivationLevel.High, EnergyLevel.High, "Feeling great", _now).Value;

        var selfCheck2 = SelfCheck.Create(_userId, DateTime.Today.AddDays(-1), MoodLevel.Neutral,
            MotivationLevel.Neutral, EnergyLevel.Neutral, "Average day", _now).Value;

        var selfChecks = new List<SelfCheck> { selfCheck1, selfCheck2 }.AsQueryable().BuildMockDbSet();
        _context.SelfChecks.Returns(selfChecks);

        var query = new GetSelfCheckHistoryQuery { UserId = _userId };

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Count.ShouldBe(2);
    }

    [Fact]
    public async Task Handle_Should_FilterByDateRange_WhenDatesProvided()
    {
        // Arrange
        var selfCheck1 = SelfCheck.Create(_userId, DateTime.Today, MoodLevel.Good,
            MotivationLevel.High, EnergyLevel.High, null, _now).Value;

        var selfCheck2 = SelfCheck.Create(_userId, DateTime.Today.AddDays(-5), MoodLevel.Neutral,
            MotivationLevel.Neutral, EnergyLevel.Neutral, null, _now).Value;

        var selfChecks = new List<SelfCheck> { selfCheck1, selfCheck2 }.AsQueryable().BuildMockDbSet();
        _context.SelfChecks.Returns(selfChecks);

        var query = new GetSelfCheckHistoryQuery
        {
            UserId = _userId,
            StartDate = DateTime.Today.AddDays(-2),
            EndDate = DateTime.Today
        };

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Count.ShouldBe(1);
        result.Value[0].CheckDate.ShouldBe(DateTime.Today);
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_WhenUserIsUnauthorized()
    {
        // Arrange
        var differentUserId = Guid.NewGuid();
        _userContext.UserId.Returns(differentUserId);

        var query = new GetSelfCheckHistoryQuery { UserId = _userId };

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(UserErrors.Unauthorized());
    }

    [Fact]
    public async Task Handle_Should_ReturnEmptyList_WhenUserHasNoChecks()
    {
        // Arrange
        var selfChecks = new List<SelfCheck>().AsQueryable().BuildMockDbSet();
        _context.SelfChecks.Returns(selfChecks);

        var query = new GetSelfCheckHistoryQuery { UserId = _userId };

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBeEmpty();
    }
}
