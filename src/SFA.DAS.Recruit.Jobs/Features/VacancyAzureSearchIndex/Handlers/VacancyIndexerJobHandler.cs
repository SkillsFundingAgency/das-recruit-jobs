using Microsoft.Extensions.Logging;
using SFA.DAS.Recruit.Jobs.Core.Http;
using SFA.DAS.Recruit.Jobs.Domain.Constants;
using SFA.DAS.Recruit.Jobs.Infrastructure.Alerting;
using SFA.DAS.Recruit.Jobs.Interfaces;
using SFA.DAS.Recruit.Jobs.OuterApi;
using System.Globalization;

namespace SFA.DAS.Recruit.Jobs.Features.VacancyAzureSearchIndex.Handlers;

public interface IVacancyIndexerJobHandler
{
    Task Handle(CancellationToken cancellationToken = default);
}

public sealed class VacancyIndexerJobHandler(IAzureSearchHelper azureSearchHelper,
    IDateTimeService dateTimeService,
    IAzureSearchDocumentFactory documentFactory,
    IRecruitJobsOuterClient recruitJobsOuterClient,
    IIndexingAlertsManager indexingAlertsManager,
    ILogger<VacancyIndexerJobHandler> logger) : IVacancyIndexerJobHandler
{
    private const int PageSize = 500;

    public async Task Handle(CancellationToken cancellationToken = default)
    {
        // Capture the time once so the index name and the vacancy snapshot agree.
        var oldStats = await azureSearchHelper.GetAliasStatisticsAsync(AzureSearchConstants.AliasName, cancellationToken);
        var now = dateTimeService.GetCurrentDateTime();
        var indexName = $"{AzureSearchConstants.IndexPrefix}{now.ToString(AzureSearchConstants.IndexDateSuffixFormat, CultureInfo.InvariantCulture)}";

        await azureSearchHelper.CreateIndex(indexName);

        long totalDocumentsCount = 0;
        var totalPages = 1;

        for (var pageNo = 1; pageNo <= totalPages; pageNo++)
        {
            var response = await recruitJobsOuterClient.GetVacancies(pageNo, PageSize, cancellationToken);

            if (!response.Success)
            {
                logger.LogError("Failed to retrieve vacancies for indexing (page {PageNo}). Alias not updated.", pageNo);
                await indexingAlertsManager.SendRaaImportAlertAsync(cancellationToken);
                throw new ApiException($"Failed to retrieve vacancies for indexing (page {pageNo}). Alias not updated.", response);
            }

            if (response.Payload is not { } payload)
            {
                break;
            }

            var documents = payload.Data.Select(documentFactory.CreateDocument).ToList();
            if (documents.Count == 0)
            {
                break;
            }

            totalPages = payload.TotalPages;

            await azureSearchHelper.UploadDocuments(indexName, documents);
            totalDocumentsCount += documents.Count;
        }

        if (totalDocumentsCount == 0)
        {
            logger.LogWarning("Vacancy indexer job found no vacancies to index. Alias not updated.");
            return;
        }

        await azureSearchHelper.UpdateAlias(AzureSearchConstants.AliasName, indexName);
        var newStats = new IndexStatistics(totalDocumentsCount);
        await indexingAlertsManager.VerifySnapshotsAsync(oldStats, newStats, cancellationToken);
        logger.LogInformation("Vacancy indexer job completed. Total documents indexed: {TotalDocumentsCount}", totalDocumentsCount);
    }
}