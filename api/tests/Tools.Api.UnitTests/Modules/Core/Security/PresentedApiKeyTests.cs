using Tools.Api.Modules.Core.ApiKeys.Domain;
using Tools.Api.Modules.Core.Security.Infrastructure;
using Xunit;

namespace Tools.Api.UnitTests.Modules.Core.Security;

public sealed class PresentedApiKeyTests
{
    // Security ne dépend pas du domaine ApiKeys : les deux marqueurs sont tenus égaux par ce test.
    [Fact]
    public void The_bearer_marker_matches_the_generated_keys() =>
        Assert.Equal(ApiKeySecret.Marker, PresentedApiKey.Marker);
}
