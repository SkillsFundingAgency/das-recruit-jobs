extern alias identity;
using System.Collections.Concurrent;
using System.Text.Json;
using Azure;
using Azure.Core;
using Azure.Core.Serialization;
using Azure.Search.Documents;
using Azure.Search.Documents.Indexes;
using Azure.Search.Documents.Indexes.Models;
using identity::Azure.Identity;
using Microsoft.Extensions.Logging;
using SFA.DAS.Recruit.Jobs.Core.Configuration;
using SFA.DAS.Recruit.Jobs.Domain.Documents;
using SFA.DAS.Recruit.Jobs.Features.VacancyAzureSearchIndex;
using SFA.DAS.Recruit.Jobs.Interfaces;

namespace SFA.DAS.Recruit.Jobs.Services;

public sealed record VacancyAzureSearchHelper : IAzureSearchHelper
{
    private static readonly string[] SuggesterFields = ["Title", "VacancyReference", "EmployerName"];

    private readonly SearchIndexClient _adminIndexClient;
    private readonly TokenCredential _credential;
    private readonly SearchClientOptions _clientOptions;
    private readonly Uri _endpoint;
    private readonly ConcurrentDictionary<string, SearchClient> _searchClients = new();
    private readonly ILogger<VacancyAzureSearchHelper> _logger;

    public VacancyAzureSearchHelper(AzureSearchIndexConfiguration configuration, ILogger<VacancyAzureSearchHelper> logger)
    {
        _logger = logger;
        _clientOptions = new SearchClientOptions
        {
            Serializer = new JsonObjectSerializer(new JsonSerializerOptions())
        };
        _credential = new DefaultAzureCredential();
        _endpoint = new Uri(configuration.AzureSearchBaseUrl);
        _adminIndexClient = new SearchIndexClient(_endpoint, _credential, _clientOptions);
    }
    
    private SearchClient GetSearchClient(string indexName) =>
        _searchClients.GetOrAdd(indexName, name => new SearchClient(_endpoint, name, _credential, _clientOptions));

    public async Task CreateIndex(string indexName)
    {
        try
        {
            var searchFields = new FieldBuilder().Build(typeof(VacancyAzureSearchDocument));
            var definition = new SearchIndex(indexName, searchFields);
            definition.Suggesters.Add(new SearchSuggester("sg", SuggesterFields));

            await _adminIndexClient.CreateOrUpdateIndexAsync(definition);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failure returned when creating index with name {IndexName}", indexName);
            throw new RequestFailedException($"Failure returned when creating index with name {indexName}", ex);
        }
    }

    public async Task DeleteIndex(string indexName)
    {
        try
        {
            await _adminIndexClient.DeleteIndexAsync(indexName);
            _searchClients.TryRemove(indexName, out _);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failure returned when deleting index with name {IndexName}", indexName);
            throw new RequestFailedException($"Failure returned when deleting index with name {indexName}", ex);
        }
    }

    public async Task UploadDocuments(string indexName, IEnumerable<VacancyAzureSearchDocument> documents)
    {
        try
        {
            await GetSearchClient(indexName).MergeOrUploadDocumentsAsync(documents);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failure returned when uploading documents to index with name {IndexName}", indexName);
            throw new RequestFailedException("Failure returned when uploading documents to index", ex);
        }
    }

    public async Task<Response<SearchIndex>> GetIndex(string indexName)
    {
        try
        {
            return await _adminIndexClient.GetIndexAsync(indexName);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failure returned when requesting index with name {IndexName}", indexName);
            throw new RequestFailedException($"Failure returned when requesting index with name {indexName}", ex);
        }
    }

    public async Task<List<SearchIndex>> GetIndexes()
    {
        try
        {
            var result = new List<SearchIndex>();
            await foreach (var index in _adminIndexClient.GetIndexesAsync())
            {
                result.Add(index);
            }
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failure returned when requesting indexes");
            throw new RequestFailedException("Failure returned when requesting indexes", ex);
        }
    }

    public async Task<SearchAlias?> GetAlias(string aliasName)
    {
        try
        {
            return await _adminIndexClient.GetAliasAsync(aliasName);
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failure returned when requesting alias {AliasName}", aliasName);
            throw new RequestFailedException($"Failure returned when requesting alias {aliasName}", ex);
        }
    }

    public async Task<Response<VacancyAzureSearchDocument>?> GetDocument(string indexName, string vacancyReference)
    {
        try
        {
            return await GetSearchClient(indexName).GetDocumentAsync<VacancyAzureSearchDocument>(vacancyReference);
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failure returned when requesting document {VacancyReference}", vacancyReference);
            return null;
        }
    }

    public async Task UpdateAlias(string aliasName, string indexName)
    {
        try
        {
            await _adminIndexClient.CreateOrUpdateAliasAsync(new SearchAlias(aliasName, indexName));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failure returned when updating alias {AliasName} for index {IndexName}", aliasName, indexName);
            throw new RequestFailedException($"Failure returned when updating alias {aliasName} for index {indexName}", ex);
        }
    }

    public async Task DeleteDocuments(string indexName, IEnumerable<string> ids)
    {
        var idList = ids as IReadOnlyCollection<string> ?? [.. ids];
        try
        {
            await GetSearchClient(indexName).DeleteDocumentsAsync("Id", idList);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failure returned when deleting document(s) with reference(s) {References}", string.Join(", ", idList));
        }
    }

    public async Task<IndexStatistics?> GetAliasStatisticsAsync(string aliasName, CancellationToken cancellationToken = default)
    {
        var alias = await GetAlias(aliasName);
        if (alias is not { Indexes.Count: > 0 })
        {
            return null;
        }

        var indexName = alias.Indexes.FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(indexName)) return await GetIndexStatisticsAsync(indexName, cancellationToken);

        _logger.LogWarning("Alias {AliasName} appears not to point to an index", aliasName);
        return null;

    }

    private async Task<IndexStatistics?> GetIndexStatisticsAsync(string indexName, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Getting index statistics for index {IndexName}", indexName);
            var stats = await _adminIndexClient.GetIndexStatisticsAsync(indexName, cancellationToken);
            if (stats is not null)
            {
                _logger.LogInformation("Document count={DocumentCount}, Storage size={StorageSize}", stats.Value.DocumentCount, stats.Value.StorageSize);
            }
            return stats == null ? null : new IndexStatistics(stats.Value.DocumentCount);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error fetching index '{IndexName}' statistics", indexName);
            return null;
        }
    }
}