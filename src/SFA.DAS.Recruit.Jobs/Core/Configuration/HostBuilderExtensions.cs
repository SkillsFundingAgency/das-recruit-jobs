using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.ApplicationInsights;
using Microsoft.Extensions.Options;
using Microsoft.FeatureManagement;
using SFA.DAS.Configuration.AzureTableStorage;
using SFA.DAS.Encoding;
using SFA.DAS.Recruit.Jobs.Features.AiVacancyReviewing;
using SFA.DAS.Recruit.Jobs.Features.DelayedNotifications;
using SFA.DAS.Recruit.Jobs.Features.DeleteStaleVacancies;
using SFA.DAS.Recruit.Jobs.Features.Notifications;
using SFA.DAS.Recruit.Jobs.Features.Reports;
using SFA.DAS.Recruit.Jobs.Features.UpdatePermissionsHandling;
using SFA.DAS.Recruit.Jobs.Features.VacanciesToArchive;
using SFA.DAS.Recruit.Jobs.Features.VacanciesToClose;
using SFA.DAS.Recruit.Jobs.Features.VacancyApplicationsFeedbackNudgeEmail;
using SFA.DAS.Recruit.Jobs.Features.VacancyAzureSearchIndex;
using SFA.DAS.Recruit.Jobs.Features.VacancyGeocoding;
using SFA.DAS.Recruit.Jobs.Features.VacancyMetrics;
using SFA.DAS.Recruit.Jobs.Features.VacancyPublishing;
using SFA.DAS.Recruit.Jobs.Infrastructure.Alerting;
using SFA.DAS.Recruit.Jobs.NServiceBus;
using SFA.DAS.Recruit.Jobs.OuterApi;
using SFA.DAS.Recruit.Jobs.Services;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using Polly;
using Polly.Extensions.Http;

namespace SFA.DAS.Recruit.Jobs.Core.Configuration;

[ExcludeFromCodeCoverage]
public static class HostBuilderExtensions
{
    public static IHostBuilder ConfigureRecruitJobs(this IHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        return builder
            .ConfigureFunctionsWebApplication()
            .ConfigureAppConfiguration(appBuilder =>
            {
                appBuilder
                    .SetBasePath(Directory.GetCurrentDirectory())
                    .AddEnvironmentVariables();

                appBuilder.AddJsonFile("local.settings.json", optional: true);

                var config = appBuilder.Build();
                var environmentName = config["Values:EnvironmentName"] ?? config["EnvironmentName"];
                if (!environmentName!.Equals("DEV", StringComparison.CurrentCultureIgnoreCase))
                {
                    appBuilder.AddAzureTableStorage(options =>
                    {
                        options.ConfigurationNameIncludesVersionNumber = true;
                        options.PreFixConfigurationKeys = false;
#if DEBUG
                        options.ConfigurationKeys = config["Values:ConfigNames"].Split(",");
                        options.StorageConnectionString = config["Values:ConfigurationStorageConnectionString"];
                        options.EnvironmentName = config["Values:EnvironmentName"];
#else
                        options.ConfigurationKeys = config["ConfigNames"].Split(",");
                        options.StorageConnectionString = config["ConfigurationStorageConnectionString"];
                        options.EnvironmentName = config["EnvironmentName"];
#endif
                    });
                }
            })
            .ConfigureNServiceBus()
            .ConfigureServices((context, services) =>
            {
                services.AddApplicationInsightsTelemetryWorkerService();
                services.ConfigureFunctionsApplicationInsights();
                services.AddLogging(loggingBuilder =>
                    {
                        loggingBuilder.AddFilter(typeof(Program).Namespace, LogLevel.Information);
                        loggingBuilder.AddFilter<ApplicationInsightsLoggerProvider>("Microsoft", LogLevel.Warning);
                    }
                );

                services.Replace(ServiceDescriptor.Singleton(typeof(IConfiguration), context.Configuration));
                services.AddOptions();

                // Configure the DAS Encoding service
                var dasEncodingConfig = new EncodingConfig {Encodings = []};
                context.Configuration.GetSection(nameof(dasEncodingConfig.Encodings)).Bind(dasEncodingConfig.Encodings);
                services.AddSingleton(dasEncodingConfig);
                services.AddSingleton<IEncodingService, EncodingService>();

                // Configure core project dependencies
                services.Configure<Features>(context.Configuration.GetSection("Features"));
                services.Configure<RecruitJobsOuterApiConfiguration>(
                    context.Configuration.GetSection("RecruitJobsOuterApiConfiguration"));
                services.Configure<AzureSearchIndexConfiguration>(
                    context.Configuration.GetSection(nameof(AzureSearchIndexConfiguration)));
                services.Configure<RecruitJobsConfiguration>(context.Configuration);
                services.AddSingleton(cfg => cfg.GetService<IOptions<RecruitJobsOuterApiConfiguration>>()!.Value);
                services.AddSingleton(cfg => cfg.GetService<IOptions<RecruitJobsConfiguration>>()!.Value);
                services.AddSingleton(cfg => cfg.GetService<IOptions<Features>>()!.Value);
                services.AddSingleton(cfg => cfg.GetService<IOptions<AzureSearchIndexConfiguration>>()!.Value);

                var jsonSerializationOptions = new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                };
                services.AddSingleton(jsonSerializationOptions);
                services.AddFeatureManagement(context.Configuration.GetSection("Features"));

                // jobs outer client
                services
                    .AddHttpClient<IJobsOuterClient, JobsOuterClient>()
                    .ConfigureHttpClient(c => c.Timeout = TimeSpan.FromMinutes(10))
                    .AddStandardResilienceHandler();

                services.AddScoped<INotificationService, NotificationService>();

                var environmentName = context.Configuration["Values:EnvironmentName"] ?? context.Configuration["EnvironmentName"];
                services.AddSingleton(new FunctionEnvironment(environmentName!));

                var alertingConfiguration = new IndexingAlertingConfiguration();
                context.Configuration.GetSection(nameof(IndexingAlertingConfiguration)).Bind(alertingConfiguration);
                services.AddSingleton<IIndexingAlertingConfiguration>(alertingConfiguration);

                if (alertingConfiguration.Enabled)
                {
                    services.AddHttpClient<ITeamsClient, TeamsClient>()
                        .AddPolicyHandler(_ => HttpPolicyExtensions
                            .HandleTransientHttpError()
                            .WaitAndRetryAsync(3, retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt))));
                }
                else
                {
                    services.AddSingleton<ITeamsClient, NoLoggingTeamsClient>();
                }
            })
            .ConfigureDelayedNotificationsFeature()
            .ConfigureUpdatePermissionsHandlingFeature()
            .ConfigureVacanciesToCloseFeature()
            .ConfigureStaleVacanciesToCloseFeature()
            .ConfigureVacancyMetrics()
            .ConfigureAiVacancyReviewingFeature()
            .ConfigureVacancyPublishingFeature()
            .ConfigureVacancyGeocodingFeature()
            .ConfigureVacanciesToArchiveFeature()
            .ConfigureNotificationsFeature()
            .ConfigureApplicationsFeedbackNudgeFeature()
            .ConfigureGenerateReportFeature()
            .ConfigureVacancyAzureSearchIndex();
    }
}