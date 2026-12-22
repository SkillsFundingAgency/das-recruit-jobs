using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SFA.DAS.Recruit.Jobs.Features.VacancyAzureSearchIndex.Handlers;
using SFA.DAS.Recruit.Jobs.Infrastructure.Alerting;
using SFA.DAS.Recruit.Jobs.Interfaces;
using SFA.DAS.Recruit.Jobs.Services;
using System.Diagnostics.CodeAnalysis;

namespace SFA.DAS.Recruit.Jobs.Features.VacancyAzureSearchIndex;

[ExcludeFromCodeCoverage]
public static class HostBuilderExtensions
{
    public static IHostBuilder ConfigureVacancyAzureSearchIndex(this IHostBuilder builder)
    {
        return builder.ConfigureServices((_, services) =>
        {
            services.AddTransient<IAzureSearchDocumentFactory, VacancyAzureSearchDocumentFactory>();
            services.AddTransient<IAzureSearchHelper, VacancyAzureSearchHelper>();
            services.AddTransient<IDateTimeService, DateTimeService>();
            services.AddTransient<IVacancyIndexerJobHandler, VacancyIndexerJobHandler>();
            services.AddTransient<IIndexingAlertsManager, IndexingAlertsManager>();
        });
    }
}