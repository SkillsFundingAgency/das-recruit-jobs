using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using SFA.DAS.Recruit.Jobs.Features.VacancyAzureSearchIndex.Handlers;

namespace SFA.DAS.Recruit.Jobs.Features.VacancyAzureSearchIndex.Endpoints;

[ExcludeFromCodeCoverage]
public class RecruitVacanciesIndexerHttpTrigger(IVacancyIndexerJobHandler vacancyIndexerJobHandler,
    ILogger<RecruitVacanciesIndexerHttpTrigger> logger)
{
    [Function(nameof(RecruitVacanciesIndexerHttpTrigger))]
    public async Task Run([HttpTrigger(AuthorizationLevel.Function, "get", "post")] HttpRequest _,
        CancellationToken cancellationToken)
    {
        try
        {
            logger.LogInformation("Recruit Vacancies Indexer HTTP function executed at: {UtcNow}", DateTime.UtcNow);
            await vacancyIndexerJobHandler.Handle(cancellationToken);
        }
        catch (Exception e)
        {
            logger.LogError(e, "An error occurred while executing the Recruit Vacancies Indexer HTTP function.");
            Console.WriteLine(e);
            throw;
        }
    }
}