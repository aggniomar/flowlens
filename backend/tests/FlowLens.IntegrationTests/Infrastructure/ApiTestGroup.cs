namespace FlowLens.IntegrationTests.Infrastructure;

/// <summary>Shares a single <see cref="FlowLensApiFactory"/> across the integration test classes.</summary>
[CollectionDefinition(Name)]
public sealed class ApiTestGroup : ICollectionFixture<FlowLensApiFactory>
{
    public const string Name = "api";
}
