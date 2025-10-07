using Application.Abstractions.Messaging;

namespace Application.Habits.GetDashboard;

public sealed record GetDashboardQuery(Guid UserId) : IQuery<DashboardResponse>;