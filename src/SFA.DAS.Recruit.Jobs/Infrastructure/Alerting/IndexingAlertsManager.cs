using System.Globalization;
using Microsoft.Extensions.Logging;
using SFA.DAS.Recruit.Jobs.Core.Configuration;
using SFA.DAS.Recruit.Jobs.Features.VacancyAzureSearchIndex;

namespace SFA.DAS.Recruit.Jobs.Infrastructure.Alerting;

public interface IIndexingAlertsManager
{
    Task VerifySnapshotsAsync(IndexStatistics? oldStats, IndexStatistics? newStats, CancellationToken cancellationToken = default);
    Task SendRaaImportAlertAsync(CancellationToken cancellationToken = default);
}

public class IndexingAlertsManager(IIndexingAlertingConfiguration config,
    FunctionEnvironment environment,
    ITeamsClient teamsClient,
    ILogger<IndexingAlertsManager> logger): IIndexingAlertsManager
{
    private const string Origin = "RAA Indexer";
    private static string Now => DateTime.UtcNow.ToString("d/M/yyyy @ HH:mm:ss", CultureInfo.InvariantCulture);
    private AlertMessage Alert(string message) => new(Origin, environment.EnvironmentName, message, Now);

    private AlertMessage ProblemReturningRaaData => Alert("The RAA API returned an error");
    private AlertMessage IndexEmptyMessage => Alert("The index contains no documents");
    private AlertMessage IndexThresholdBreachedMessage(int value) => Alert($"A {value}% decrease in documents has been detected");

    public async Task VerifySnapshotsAsync(IndexStatistics? oldStats, IndexStatistics? newStats, CancellationToken cancellationToken = default)
    {
        try
        {
            if (oldStats is null || newStats is null)
            {
                return;
            }
            await CompareSnapshotsAsync(oldStats.Value, newStats.Value, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Exception occured whilst trying to verify the index statistics");
        }
    }

    public async Task SendRaaImportAlertAsync(CancellationToken cancellationToken = default)
    {
        await SendAlertAsync(ProblemReturningRaaData, cancellationToken);
    }

    private async Task SendAlertAsync(AlertMessage alertMessage, CancellationToken cancellationToken = default)
    {
        try
        {
            logger.LogError("Alert manager is sending the following message: {Message}", alertMessage.Detail);
            var result = await teamsClient.PostMessageAsync(alertMessage, cancellationToken);
            if (!result.Ok)
            {
                logger.LogError("Posting the alert message failed. Response status code was '{StatusCode}'", result.StatusCode);
            }
        }
        catch (Exception e)
        {
            logger.LogError(e, "Exception occured whilst trying to send an alert.");
        }
    }

    private async Task CompareSnapshotsAsync(IndexStatistics before, IndexStatistics after, CancellationToken cancellationToken = default)
    {
        var countAfter = after.DocumentCount;
        if (countAfter is 0)
        {
            await SendAlertAsync(IndexEmptyMessage, cancellationToken);
            return;
        }
        
        var countBefore = before.DocumentCount;
        var diff = countAfter - countBefore;
        if (diff is not 0)
        {
            var change = countBefore is 0 ? 0 : (double)diff / countBefore * 100;
            if (change <= -config.DocumentDecreasePercentageThreshold)
            {
                await SendAlertAsync(IndexThresholdBreachedMessage(Math.Abs((int)Math.Round(change))), cancellationToken);
            }    
        }
    }
}