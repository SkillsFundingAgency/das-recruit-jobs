using Moq.Protected;
using SFA.DAS.Recruit.Jobs.Domain;
using SFA.DAS.Recruit.Jobs.OuterApi;
using System.Net;
using System.Text.Json;

namespace SFA.DAS.Recruit.Jobs.UnitTests.OuterApi.RecruitJobsOuterClientTests;

[TestFixture]
internal class WhenGettingVacancies
{
    [Test]
    public async Task Then_The_Request_Contains_The_Requested_Page_And_Page_Size()
    {
        // arrange
        const int pageNo = 3;
        const int pageSize = 25;
        HttpRequestMessage? capturedRequest = null;
        CancellationToken capturedCancellationToken = CancellationToken.None;
        var handler = new Mock<HttpMessageHandler>();
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .Callback<HttpRequestMessage, CancellationToken>((request, token) =>
            {
                capturedRequest = request;
                capturedCancellationToken = token;
            })
            .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(JsonSerializer.Serialize(
                    new PagedResponse<VacancySearchIndexResponse> { Data = [], Page = 1, TotalPages = 1 },
                    RecruitJobsOuterClientTestExtensions.SerializerOptions))
            });
        var sut = CreateSut(handler.Object);
        using var cancellationSource = new CancellationTokenSource();

        // act
        await sut.GetVacancies(pageNo, pageSize, cancellationSource.Token);

        // assert
        capturedRequest.Should().NotBeNull();
        capturedRequest!.RequestUri.Should().Be(new Uri("http://localhost:8080/vacancies?pageNo=3&pageSize=25"));
        capturedRequest.Method.Should().Be(HttpMethod.Get);
        capturedRequest.Headers.GetValues("X-Version").Single().Should().Be("1");
        capturedCancellationToken.CanBeCanceled.Should().BeTrue();
    }

    [Test, MoqAutoData]
    public async Task Then_The_Vacancy_Response_Is_Returned_Correctly(PagedResponse<VacancySearchIndexResponse> response)
    {
        // arrange
        var httpResponse = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(JsonSerializer.Serialize(response, RecruitJobsOuterClientTestExtensions.SerializerOptions))
        };
        var handler = new Mock<HttpMessageHandler>();
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(httpResponse);
        var sut = CreateSut(handler.Object);

        // act
        var result = await sut.GetVacancies(2, 50, CancellationToken.None);

        // assert
        result.Success.Should().BeTrue();
        result.StatusCode.Should().Be(HttpStatusCode.OK);
        result.Payload.Should().BeEquivalentTo(response);
    }

    [Test]
    public async Task Then_A_Failed_Response_Is_Propagated()
    {
        // arrange
        const string errorContent = "Vacancy service unavailable";
        var httpResponse = new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
        {
            Content = new StringContent(errorContent)
        };
        var handler = new Mock<HttpMessageHandler>();
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(httpResponse);
        var sut = CreateSut(handler.Object);

        // act
        var result = await sut.GetVacancies(1, 500, CancellationToken.None);

        // assert
        result.Success.Should().BeFalse();
        result.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        result.ErrorContent.Should().Be(errorContent);
    }

    private static RecruitJobsOuterClient CreateSut(HttpMessageHandler handler)
    {
        var httpClient = new HttpClient(handler);
        var config = new SFA.DAS.Recruit.Jobs.Core.Configuration.RecruitJobsOuterApiConfiguration
        {
            BaseUrl = "http://localhost:8080",
            Key = "test-key"
        };

        return new RecruitJobsOuterClient(httpClient, config, RecruitJobsOuterClientTestExtensions.SerializerOptions);
    }
}