using SkillDistribution.Features.Config;
using SkillDistribution.Features.Workout;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Utils;

namespace SkillDistribution.Features
{
    [Injectable(TypePriority = OnLoadOrder.Routers + 1)]
    internal class SkillDistributionRouter(
        JsonUtil jsonUtil,
        SkillDistributionConfig config,
        WorkoutController workoutController
    ) : StaticRouter(
        jsonUtil,
        [
             new RouteAction<EmptyRequestData>(
                "/skill-distribution/config",
                (url, info, sessionId, output, cancellationToken) => new ValueTask<string>(jsonUtil.Serialize(config)!)
            ),
            new RouteAction<WorkoutRequest>(
                "/skill-distribution/workout",
                (url, info, sessionId, output, cancellationToken) => workoutController.FinishWorkout(sessionId, info, cancellationToken)
            )
        ]
    )
    { }
}
