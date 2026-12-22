using SFA.DAS.Recruit.Jobs.Domain;
using SFA.DAS.Recruit.Jobs.Domain.Documents;

namespace SFA.DAS.Recruit.Jobs.Interfaces;

public interface IAzureSearchDocumentFactory
{
    VacancyAzureSearchDocument CreateDocument(VacancySearchIndexResponse vacancy);
}