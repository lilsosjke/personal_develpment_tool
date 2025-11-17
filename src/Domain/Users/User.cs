using Domain.Goals;
using Domain.SelfChecks;
using SharedKernel;

namespace Domain.Users;

public sealed class User : Entity
{
    public Guid Id { get; set; }
    public string Email { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string PasswordHash { get; set; }

    // Navigation properties
    public ICollection<Goal> Goals { get; set; } = new List<Goal>();
    public ICollection<ProgressLog> ProgressLogs { get; set; } = new List<ProgressLog>();
    public ICollection<SelfCheck> SelfChecks { get; set; } = new List<SelfCheck>();
}
