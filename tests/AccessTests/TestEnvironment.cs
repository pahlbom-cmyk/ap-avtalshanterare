using AP.Contracts.AccessTests.Dataverse;
using AP.Contracts.AccessTests.Simulation;
using Xunit;

namespace AP.Contracts.AccessTests;

/// <summary>
/// Chooses the target from AVTAL_TEST_TARGET:
///   dataverse (default)      the real environment. Without configuration every test fails.
///   sim-reference            the in-memory model of ADR-002 without defects.
///   sim-unprotected          the same model with every defect switched on.
///   sim-defect:Name          one named defect (see Simulation.Defect).
/// </summary>
public sealed class TestEnvironment : IAsyncLifetime
{
    public IAccessTarget Target { get; private set; } = null!;
    public SeedData Seed { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        var choice = Environment.GetEnvironmentVariable("AVTAL_TEST_TARGET") ?? "dataverse";
        Target = choice switch
        {
            "dataverse" => new DataverseTarget(),
            "sim-reference" => new InMemoryTarget(Defect.None),
            "sim-unprotected" => new InMemoryTarget(Defect.All),
            _ when choice.StartsWith("sim-defect:") => new InMemoryTarget(Enum.Parse<Defect>(choice["sim-defect:".Length..])),
            _ => throw new TargetNotReadyException($"Okänt värde på AVTAL_TEST_TARGET: {choice}"),
        };
        Seed = await Target.SeedAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;
}

[CollectionDefinition("access")]
public sealed class AccessCollection : ICollectionFixture<TestEnvironment>;
