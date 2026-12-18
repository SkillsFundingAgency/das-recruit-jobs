namespace SFA.DAS.Recruit.Jobs.OuterApi.Vacancy;

public sealed record GetVacanciesApiResponse
{
    public IEnumerable<Domain.Vacancy> Vacancies { get; set; } = null!;
    public int PageSize { get; set; }
    public int PageNo { get; set; }
    public int TotalPages { get; set; }
}