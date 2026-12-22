using SFA.DAS.Recruit.Jobs.Domain;
using SFA.DAS.Recruit.Jobs.Domain.Documents;
using SFA.DAS.Recruit.Jobs.Services;

namespace SFA.DAS.Recruit.Jobs.UnitTests.Services;

[TestFixture]
public class VacancyAzureSearchDocumentFactoryTests
{
    [Test, MoqAutoData]
    public void CreateDocument_WhenVacancyIsProvided_ShouldMapAllIndexedFields(VacancySearchIndexResponse vacancy)
    {
        // Arrange
        var sut = new VacancyAzureSearchDocumentFactory();

        // Act
        var result = sut.CreateDocument(vacancy);

        // Assert
        result.Should().BeEquivalentTo(new VacancyAzureSearchDocument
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
            CreatedDate = new DateTimeOffset(vacancy.CreatedDate.GetValueOrDefault()),
            LastUpdatedDate = new DateTimeOffset(vacancy.LastUpdatedDate.GetValueOrDefault()),
            ClosedDate = new DateTimeOffset(vacancy.ClosedDate.GetValueOrDefault()),
            DeletedDate = new DateTimeOffset(vacancy.DeletedDate.GetValueOrDefault()),
            LiveDate = new DateTimeOffset(vacancy.LiveDate.GetValueOrDefault()),
            StartDate = new DateTimeOffset(vacancy.StartDate.GetValueOrDefault()),
            ClosingDate = new DateTimeOffset(vacancy.ClosingDate.GetValueOrDefault()),
            ArchivedDate = new DateTimeOffset(vacancy.ArchivedDate.GetValueOrDefault()),
            SubmittedDate = new DateTimeOffset(vacancy.SubmittedDate.GetValueOrDefault())
        });
    }
}
