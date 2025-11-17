using Microsoft.EntityFrameworkCore;

namespace Application.Tests.TestHelpers;

public static class MockDbSetExtensions
{
    public static DbSet<T> BuildMockDbSet<T>(this IQueryable<T> source) where T : class
    {
        var mockSet = Substitute.For<DbSet<T>, IQueryable<T>>();

        ((IQueryable<T>)mockSet).Provider.Returns(source.Provider);
        ((IQueryable<T>)mockSet).Expression.Returns(source.Expression);
        ((IQueryable<T>)mockSet).ElementType.Returns(source.ElementType);
        ((IQueryable<T>)mockSet).GetEnumerator().Returns(source.GetEnumerator());

        return mockSet;
    }
}
