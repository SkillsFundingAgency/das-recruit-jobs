using System.Net;
using SFA.DAS.Recruit.Jobs.Core.Http;
using SFA.DAS.Recruit.Jobs.Domain;
using SFA.DAS.Recruit.Jobs.Domain.Constants;
using SFA.DAS.Recruit.Jobs.Domain.Documents;
using SFA.DAS.Recruit.Jobs.Features.VacancyAzureSearchIndex;
using SFA.DAS.Recruit.Jobs.Features.VacancyAzureSearchIndex.Handlers;
using SFA.DAS.Recruit.Jobs.Infrastructure.Alerting;
using SFA.DAS.Recruit.Jobs.Interfaces;
using SFA.DAS.Recruit.Jobs.OuterApi;
using SFA.DAS.Recruit.Jobs.OuterApi.Vacancy;

namespace SFA.DAS.Recruit.Jobs.UnitTests.Features.VacancyAzureSearchIndex.Handlers;

public class WhenHandlingVacancyIndexerJob
{
    [Test, MoqAutoData]
    public async Task Then_Vacancies_Spanning_Multiple_Pages_Are_Indexed(
        DateTime now,
        VacancySearchIndexResponse vacancy1,
        VacancySearchIndexResponse vacancy2,
        VacancyAzureSearchDocument document1,
        VacancyAzureSearchDocument document2,
        [Frozen] Mock<IDateTimeService> dateTimeService,
        [Frozen] Mock<IAzureSearchHelper> azureSearchHelper,
        [Frozen] Mock<IAzureSearchDocumentFactory> documentFactory,
        [Frozen] Mock<IRecruitJobsOuterClient> recruitJobsOuterClient,
        [Frozen] Mock<IIndexingAlertsManager> indexingAlertsManager,
        [Greedy] VacancyIndexerJobHandler sut)
    {
        // arrange
        var indexName = $"{AzureSearchConstants.IndexPrefix}{now.ToString(AzureSearchConstants.IndexDateSuffixFormat, System.Globalization.CultureInfo.InvariantCulture)}";
        var oldStats = new IndexStatistics(5);
        vacancy1.VacancyReference = 1;
        vacancy2.VacancyReference = 2;
        document1.Id = vacancy1.Id.ToString();
        document2.Id = vacancy2.Id.ToString();
        documentFactory.Setup(x => x.CreateDocument(vacancy1)).Returns(document1);
        documentFactory.Setup(x => x.CreateDocument(vacancy2)).Returns(document2);
        dateTimeService.Setup(x => x.GetCurrentDateTime()).Returns(now);
        azureSearchHelper
            .Setup(x => x.GetAliasStatisticsAsync(AzureSearchConstants.AliasName, CancellationToken.None))
            .ReturnsAsync(oldStats);
        var uploadedDocuments = new List<IEnumerable<VacancyAzureSearchDocument>>();
        azureSearchHelper
            .Setup(x => x.UploadDocuments(indexName, It.IsAny<IEnumerable<VacancyAzureSearchDocument>>()))
            .Callback<string, IEnumerable<VacancyAzureSearchDocument>>((_, documents) => uploadedDocuments.Add(documents))
            .Returns(Task.CompletedTask);
        recruitJobsOuterClient
            .SetupSequence(x => x.GetVacancies(It.IsAny<int>(), It.IsAny<int>(), CancellationToken.None))
            .ReturnsAsync(new ApiResponse<PagedResponse<VacancySearchIndexResponse>>(HttpStatusCode.OK, new PagedResponse<VacancySearchIndexResponse> { Data = [vacancy1], TotalPages = 2 }))
            .ReturnsAsync(new ApiResponse<PagedResponse<VacancySearchIndexResponse>>(HttpStatusCode.OK, new PagedResponse<VacancySearchIndexResponse> { Data = [vacancy2], TotalPages = 2 }));

        // act
        await sut.Handle(CancellationToken.None);

        // assert
        uploadedDocuments.SelectMany(documents => documents).Should().BeEquivalentTo([document1, document2]);
        recruitJobsOuterClient.Verify(x => x.GetVacancies(1, 500, CancellationToken.None), Times.Once);
        recruitJobsOuterClient.Verify(x => x.GetVacancies(2, 500, CancellationToken.None), Times.Once);
        azureSearchHelper.Verify(x => x.UpdateAlias(AzureSearchConstants.AliasName, indexName), Times.Once);
        indexingAlertsManager.Verify(x => x.VerifySnapshotsAsync(oldStats, new IndexStatistics(2), CancellationToken.None), Times.Once);
    }

    [Test, MoqAutoData]
    public async Task Then_A_Failed_Vacancy_Request_Sends_Alert_And_Throws_Without_Updating_Alias(
        DateTime now,
        [Frozen] Mock<IDateTimeService> dateTimeService,
        [Frozen] Mock<IAzureSearchHelper> azureSearchHelper,
        [Frozen] Mock<IRecruitJobsOuterClient> recruitJobsOuterClient,
        [Frozen] Mock<IIndexingAlertsManager> indexingAlertsManager,
        [Greedy] VacancyIndexerJobHandler sut)
    {
        // arrange
        var indexName = $"{AzureSearchConstants.IndexPrefix}{now.ToString(AzureSearchConstants.IndexDateSuffixFormat, System.Globalization.CultureInfo.InvariantCulture)}";
        dateTimeService.Setup(x => x.GetCurrentDateTime()).Returns(now);
        azureSearchHelper.Setup(x => x.CreateIndex(indexName)).Returns(Task.CompletedTask);
        recruitJobsOuterClient
            .Setup(x => x.GetVacancies(1, 500, CancellationToken.None))
            .ReturnsAsync(new ApiResponse<PagedResponse<VacancySearchIndexResponse>>(HttpStatusCode.InternalServerError, null, "Internal error"));

        // act
        Func<Task> act = () => sut.Handle(CancellationToken.None);

        // assert
        await act.Should().ThrowAsync<ApiException>().WithMessage("*page 1*");
        indexingAlertsManager.Verify(x => x.SendRaaImportAlertAsync(CancellationToken.None), Times.Once);
        azureSearchHelper.Verify(x => x.UpdateAlias(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Test, MoqAutoData]
    public async Task Then_No_Vacancies_Are_Returned_Without_Updating_Alias(
        DateTime now,
        [Frozen] Mock<IDateTimeService> dateTimeService,
        [Frozen] Mock<IAzureSearchHelper> azureSearchHelper,
        [Frozen] Mock<IRecruitJobsOuterClient> recruitJobsOuterClient,
        [Frozen] Mock<IIndexingAlertsManager> indexingAlertsManager,
        [Greedy] VacancyIndexerJobHandler sut)
    {
        // arrange
        var indexName = $"{AzureSearchConstants.IndexPrefix}{now.ToString(AzureSearchConstants.IndexDateSuffixFormat, System.Globalization.CultureInfo.InvariantCulture)}";
        dateTimeService.Setup(x => x.GetCurrentDateTime()).Returns(now);
        azureSearchHelper.Setup(x => x.CreateIndex(indexName)).Returns(Task.CompletedTask);
        recruitJobsOuterClient
            .Setup(x => x.GetVacancies(1, 500, CancellationToken.None))
            .ReturnsAsync(new ApiResponse<PagedResponse<VacancySearchIndexResponse>>(HttpStatusCode.OK, new PagedResponse<VacancySearchIndexResponse> { Data = [], TotalPages = 1 }));

        // act
        await sut.Handle(CancellationToken.None);

        // assert
        azureSearchHelper.Verify(x => x.UploadDocuments(It.IsAny<string>(), It.IsAny<IEnumerable<VacancyAzureSearchDocument>>()), Times.Never);
        azureSearchHelper.Verify(x => x.UpdateAlias(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        indexingAlertsManager.Verify(x => x.VerifySnapshotsAsync(It.IsAny<IndexStatistics?>(), It.IsAny<IndexStatistics?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test, MoqAutoData]
    public async Task Then_A_Response_Without_Payload_Does_Not_Update_Alias(
        DateTime now,
        [Frozen] Mock<IDateTimeService> dateTimeService,
        [Frozen] Mock<IAzureSearchHelper> azureSearchHelper,
        [Frozen] Mock<IRecruitJobsOuterClient> recruitJobsOuterClient,
        [Greedy] VacancyIndexerJobHandler sut)
    {
        // arrange
        var indexName = $"{AzureSearchConstants.IndexPrefix}{now.ToString(AzureSearchConstants.IndexDateSuffixFormat, System.Globalization.CultureInfo.InvariantCulture)}";
        dateTimeService.Setup(x => x.GetCurrentDateTime()).Returns(now);
        azureSearchHelper.Setup(x => x.CreateIndex(indexName)).Returns(Task.CompletedTask);
        recruitJobsOuterClient
            .Setup(x => x.GetVacancies(1, 500, CancellationToken.None))
            .ReturnsAsync(new ApiResponse<PagedResponse<VacancySearchIndexResponse>>(HttpStatusCode.OK, null));

        // act
        await sut.Handle(CancellationToken.None);

        // assert
        azureSearchHelper.Verify(x => x.UpdateAlias(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }
}
