using Microsoft.Azure.Functions.Worker;
using SFA.DAS.Recruit.Jobs.Features.VacancyAzureSearchIndex.Endpoints;
using SFA.DAS.Recruit.Jobs.Features.VacancyAzureSearchIndex.Handlers;

namespace SFA.DAS.Recruit.Jobs.UnitTests.Features.VacancyAzureSearchIndex.Endpoints;

public class WhenRecruitVacanciesIndexerTimerJobTriggered
{
    [Test, MoqAutoData]
    public async Task Then_The_Index_Is_Created([Frozen] Mock<IVacancyIndexerJobHandler> handler,
        [Greedy] RecruitVacanciesIndexerTimerTrigger sut,
        CancellationToken cancellationToken)
    {
        // arrange

        // act
        await sut.Run(It.IsAny<TimerInfo>(), cancellationToken);

        // assert
        handler.Verify(x => x.Handle(cancellationToken), Times.Once());
    }
}