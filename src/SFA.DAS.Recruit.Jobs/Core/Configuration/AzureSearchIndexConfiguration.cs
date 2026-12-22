using System.Diagnostics.CodeAnalysis;

namespace SFA.DAS.Recruit.Jobs.Core.Configuration;

[ExcludeFromCodeCoverage]
public sealed record AzureSearchIndexConfiguration
{
    public required string AzureSearchBaseUrl { get; set; }
}