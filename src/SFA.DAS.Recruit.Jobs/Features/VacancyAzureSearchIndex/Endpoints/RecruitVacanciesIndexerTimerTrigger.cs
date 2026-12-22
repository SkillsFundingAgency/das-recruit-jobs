using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using SFA.DAS.Recruit.Jobs.Features.VacancyAzureSearchIndex.Handlers;
using System.Diagnostics.CodeAnalysis;

namespace SFA.DAS.Recruit.Jobs.Features.VacancyAzureSearchIndex.Endpoints;

[ExcludeFromCodeCoverage]
public class RecruitVacanciesIndexerTimerTrigger(IVacancyIndexerJobHandler vacancyIndexerJobHandler,
    ILogger<RecruitVacanciesIndexerTimerTrigger> logger)
{
    [Function(nameof(RecruitVacanciesIndexerTimerTrigger))]
    public async Task Run([TimerTrigger("0 5-19/4 * * *")] TimerInfo _,
        CancellationToken cancellationToken)
    {
        try
        {
            logger.LogInformation("Recruit Vacancies Indexer Timer function executed at: {UtcNow}", DateTime.UtcNow);
            await vacancyIndexerJobHandler.Handle(cancellationToken);
        }
        catch (Exception e)
        {
            logger.LogError(e, "An error occurred while executing the Recruit Vacancies Indexer Timer function.");
            Console.WriteLine(e);
            throw;
        }
    }
}