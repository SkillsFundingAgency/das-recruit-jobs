namespace SFA.DAS.Recruit.Jobs.Domain;

public sealed record Vacancy
{
    public Guid Id { get; set; }
    public required string VacancyReference { get; set; }
    public long AccountId { get; set; }
    public long Ukprn { get; set; }
    public long AccountLegalEntityId { get; set; }
    public string? Title { get; set; }
    public string? EmployerName { get; set; }
    public required VacancyStatus Status { get; set; }
    public required OwnerType OwnerType { get; set; }

    public ClosureReason? ClosureReason { get; set; }
    public EmployerNameOption? EmployerNameOption { get; set; }
    public AvailableWhere? EmployerLocationOption { get; set; }
    public List<Address>? EmployerLocations { get; set; }

    public DateTime CreatedDate { get; set; }
    public DateTime LastUpdatedDate { get; set; }
    public DateTime ClosedDate { get; set; }
    public DateTime DeletedDate { get; set; }
    public DateTime LiveDate { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime ClosingDate { get; set; }
    public DateTime ArchivedDate { get; set; }
    public DateTime SubmittedDate { get; set; }
}