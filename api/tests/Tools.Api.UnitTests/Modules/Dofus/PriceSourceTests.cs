using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Dofus.Items.Domain;
using Xunit;

namespace Tools.Api.UnitTests.Modules.Dofus;

public sealed class PriceSourceTests
{
    [Theory]
    [InlineData(null, PriceSource.MANUAL)]
    [InlineData(" ", PriceSource.MANUAL)]
    [InlineData("manual", PriceSource.MANUAL)]
    [InlineData(" Capture ", PriceSource.CAPTURE)]
    public void La_source_est_lue_sans_tenir_compte_de_la_casse(string? value, PriceSource expected)
    {
        Assert.Equal(expected, PriceSources.Parse(value));
    }

    [Fact]
    public void Une_source_inconnue_est_refusee()
    {
        Assert.Equal("PRICE_SOURCE_INVALID", Assert.Throws<AppException>(() => PriceSources.Parse("foo")).Code);
    }
}
