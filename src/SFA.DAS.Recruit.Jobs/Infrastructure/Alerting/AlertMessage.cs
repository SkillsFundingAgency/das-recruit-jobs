namespace SFA.DAS.Recruit.Jobs.Infrastructure.Alerting;

public sealed record AlertMessage(string Origin,
    string Environment,
    string Detail,
    string Timestamp);