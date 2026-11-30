namespace CoreSolution.Shared.Application.Behaviors;

public sealed record SessionBehaviorOptions(string InitialStep, string ServiceName)
{
    private const int DefaultAccessRecheckIntervalSeconds = 60;

    public TimeSpan AccessRecheckInterval { get; init; } = TimeSpan.FromSeconds(DefaultAccessRecheckIntervalSeconds);
}
