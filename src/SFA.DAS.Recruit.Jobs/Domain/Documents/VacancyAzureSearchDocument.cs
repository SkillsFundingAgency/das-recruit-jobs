using Azure.Search.Documents.Indexes;

namespace SFA.DAS.Recruit.Jobs.Domain.Documents;

public sealed record VacancyAzureSearchDocument
{
    [SimpleField(IsKey = true)]
    public required string Id { get; set; } = null!;

    [SimpleField(IsFilterable = true, IsSortable = true)]
    public string VacancyReference { get; set; } = null!;

    [SimpleField(IsFilterable = true)]
    public long AccountId { get; set; }

    [SimpleField(IsFilterable = true)]
    public long Ukprn { get; set; }

    [SimpleField(IsFilterable = true)]
    public long AccountLegalEntityId { get; set; }

    [SearchableField]
    public string? Title { get; set; }

    [SearchableField]
    public string? EmployerName { get; set; }

    [SimpleField(IsFilterable = true)]
    public required string Status { get; set; }

    [SimpleField]
    public required string OwnerType { get; set; }

    [SimpleField(IsSortable = true)]
    public DateTimeOffset CreatedDate { get; set; }

    [SimpleField(IsSortable = true)]
    public DateTimeOffset LastUpdatedDate { get; set; }

    [SimpleField]
    public DateTimeOffset ClosedDate { get; set; }

    [SimpleField]
    public DateTimeOffset DeletedDate{ get; set; }

    [SimpleField]
    public DateTimeOffset LiveDate { get; set; }

    [SimpleField]
    public DateTimeOffset StartDate { get; set; }

    [SimpleField]
    public DateTimeOffset ClosingDate { get; set; }

    [SimpleField]
    public DateTimeOffset ArchivedDate { get; set; }

    [SimpleField]
    public DateTimeOffset SubmittedDate { get; set; }
}