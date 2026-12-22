namespace SFA.DAS.Recruit.Jobs.OuterApi;

public sealed record PagedResponse<T>
{
    public required List<T> Data { get; set; }
    public int Page { get; set; }
    public int TotalPages { get; set; }
}