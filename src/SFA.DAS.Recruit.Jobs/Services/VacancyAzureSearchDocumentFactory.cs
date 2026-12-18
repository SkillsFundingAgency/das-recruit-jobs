using SFA.DAS.Recruit.Jobs.Domain;
using SFA.DAS.Recruit.Jobs.Domain.Documents;
using SFA.DAS.Recruit.Jobs.Interfaces;

namespace SFA.DAS.Recruit.Jobs.Services;

public sealed record VacancyAzureSearchDocumentFactory : IAzureSearchDocumentFactory
{
    public VacancyAzureSearchDocument CreateDocument(Vacancy vacancy)
    {
        return new VacancyAzureSearchDocument
        {
            Id = vacancy.Id.ToString(),
            VacancyReference = vacancy.VacancyReference,
            AccountId = vacancy.AccountId,
            Ukprn = vacancy.Ukprn,
            AccountLegalEntityId = vacancy.AccountLegalEntityId,
            Title = vacancy.Title,
            EmployerName = vacancy.EmployerName,
            Status = vacancy.Status.ToString(),
            OwnerType = vacancy.OwnerType.ToString(),
            CreatedDate = vacancy.CreatedDate,
            SubmittedDate = vacancy.SubmittedDate,
            ArchivedDate = vacancy.ArchivedDate,
            ClosedDate = vacancy.ClosedDate,
            DeletedDate = vacancy.DeletedDate,
            LiveDate = vacancy.LiveDate,
            StartDate = vacancy.StartDate,
            ClosingDate = vacancy.ClosingDate
        };
    }
}