using SFA.DAS.Recruit.Jobs.Domain;
using SFA.DAS.Recruit.Jobs.Domain.Documents;
using SFA.DAS.Recruit.Jobs.Interfaces;

namespace SFA.DAS.Recruit.Jobs.Services;

public sealed record VacancyAzureSearchDocumentFactory : IAzureSearchDocumentFactory
{
    public VacancyAzureSearchDocument CreateDocument(VacancySearchIndexResponse vacancy)
    {
        return new VacancyAzureSearchDocument
        {
            Id = vacancy.Id.ToString(),
            VacancyReference = vacancy.VacancyReference.ToString(),
            AccountId = vacancy.AccountId,
            Ukprn = vacancy.Ukprn,
            AccountLegalEntityId = vacancy.AccountLegalEntityId,
            Title = vacancy.Title,
            EmployerName = vacancy.EmployerName,
            Status = vacancy.Status.ToString(),
            OwnerType = vacancy.OwnerType.ToString(),
            CreatedDate = vacancy.CreatedDate.GetValueOrDefault(),
            LastUpdatedDate = vacancy.LastUpdatedDate.GetValueOrDefault(),
            SubmittedDate = vacancy.SubmittedDate.GetValueOrDefault(),
            ArchivedDate = vacancy.ArchivedDate.GetValueOrDefault(),
            ClosedDate = vacancy.ClosedDate.GetValueOrDefault(),
            DeletedDate = vacancy.DeletedDate.GetValueOrDefault(),
            LiveDate = vacancy.LiveDate.GetValueOrDefault(),
            StartDate = vacancy.StartDate.GetValueOrDefault(),
            ClosingDate = vacancy.ClosingDate.GetValueOrDefault()
        };
    }
}