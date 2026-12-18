using SFA.DAS.Recruit.Jobs.Interfaces;

namespace SFA.DAS.Recruit.Jobs.Services;

public class DateTimeService : IDateTimeService
{
    public DateTime GetCurrentDateTime()
    {
        return DateTime.UtcNow;
    }
}