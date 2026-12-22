using SFA.DAS.Recruit.Jobs.Core.Configuration;
using SFA.DAS.Recruit.Jobs.Infrastructure.Alerting;

namespace SFA.DAS.Recruit.Jobs.UnitTests.Indexing;

public class WhenSendingRaaImportAlert
{
    [Test, MoqAutoData]
    public async Task SendRaaImportAlertAsync_Calls_The_Teams_Api(
        [Frozen] Mock<ITeamsClient> teamsClient,
        [Frozen] FunctionEnvironment environment,
        IndexingAlertsManager sut)
    {
        // arrange
        AlertMessage? capturedMessage = null;
        teamsClient
            .Setup(x => x.PostMessageAsync(It.IsAny<AlertMessage>(), It.IsAny<CancellationToken>()))
            .Callback((AlertMessage message, CancellationToken _) => { capturedMessage = message; });

        // act
        await sut.SendRaaImportAlertAsync();

        // assert
        teamsClient.Verify(x => x.PostMessageAsync(It.IsAny<AlertMessage>(), It.IsAny<CancellationToken>()), Times.Once);
        capturedMessage.Should().NotBeNull();
        capturedMessage.Origin.Should().Be("RAA Indexer");
        capturedMessage.Detail.Should().Be("The RAA API returned an error");
        capturedMessage.Environment.Should().Be(environment.EnvironmentName);
    }
    
    [Test, MoqAutoData]
    public async Task SendRaaImportAlertAsync_Handles_Teams_Exceptions(
        [Frozen] Mock<ITeamsClient> teamsClient,
        IndexingAlertsManager sut)
    {
        // arrange
        teamsClient.Setup(x => x.PostMessageAsync(It.IsAny<AlertMessage>(), It.IsAny<CancellationToken>())).ThrowsAsync(new Exception());
        var action = async () => await sut.SendRaaImportAlertAsync();
        
        // act/assert
        await action.Should().NotThrowAsync();
        teamsClient.Verify(x => x.PostMessageAsync(It.IsAny<AlertMessage>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}