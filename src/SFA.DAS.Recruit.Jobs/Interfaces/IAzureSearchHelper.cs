using Azure;
using Azure.Search.Documents.Indexes.Models;
using SFA.DAS.Recruit.Jobs.Domain.Documents;

namespace SFA.DAS.Recruit.Jobs.Interfaces;

public interface IAzureSearchHelper
{
    Task CreateIndex(string indexName);
    Task<Response<SearchIndex>> GetIndex(string indexName);
    Task DeleteIndex(string indexName);
    Task UploadDocuments(string indexName, IEnumerable<VacancyAzureSearchDocument> documents);
    Task<List<SearchIndex>> GetIndexes();
    Task<SearchAlias?> GetAlias(string aliasName);
    Task UpdateAlias(string aliasName, string indexName);
    Task<Response<VacancyAzureSearchDocument>?> GetDocument(string indexName, string vacancyReference);
    Task DeleteDocuments(string indexName, IEnumerable<string> ids);
}