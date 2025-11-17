using Infrastructure.DomainEvents;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;
using SharedKernel;

namespace Infrastructure.Database;

/// <summary>
/// Design-time factory for creating ApplicationDbContext instances during migrations.
/// This allows EF Core tools to create the context without needing the full application services.
/// </summary>
public sealed class ApplicationDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        // Build configuration - look in Web.Api directory for appsettings
        string basePath = Path.Combine(Directory.GetCurrentDirectory(), "..", "Web.Api");
        if (!Directory.Exists(basePath))
        {
            basePath = Path.Combine(Directory.GetCurrentDirectory(), "src", "Web.Api");
        }

        IConfigurationRoot configuration = new ConfigurationBuilder()
            .SetBasePath(basePath)
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .Build();

        // Get connection string
        string? connectionString = configuration.GetConnectionString("Database");

        // Create DbContext options (use same provider as runtime: SQLite)
        DbContextOptionsBuilder<ApplicationDbContext> optionsBuilder = new();
        optionsBuilder.UseSqlite(connectionString)
            .UseSnakeCaseNamingConvention();

        // Create a mock domain events dispatcher for design-time
        MockDomainEventsDispatcher mockDispatcher = new();

        return new ApplicationDbContext(optionsBuilder.Options, mockDispatcher);
    }

    /// <summary>
    /// Mock implementation of IDomainEventsDispatcher for design-time context creation.
    /// </summary>
    private sealed class MockDomainEventsDispatcher : IDomainEventsDispatcher
    {
        public Task DispatchAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }
    }
}
