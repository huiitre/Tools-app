using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Health.WeightLogs.Domain;
using Xunit;

namespace Tools.Api.UnitTests.Modules.Health;

public sealed class WeightLogDomainTests
{
    private static readonly DateTimeOffset SomeDate = DateTimeOffset.Parse("2026-12-10T08:00:00Z");

    private static string CodeOf(Action action) => Assert.ThrowsAny<AppException>(action).Code;

    [Fact]
    public void Une_pesee_sans_date_est_datee_de_maintenant()
    {
        var before = DateTimeOffset.UtcNow;

        var weightLog = WeightLog.Create(80m, null, null);

        Assert.Null(weightLog.Id);
        Assert.InRange(weightLog.LogDate, before, DateTimeOffset.UtcNow);
    }

    [Fact]
    public void Une_pesee_sans_poids_est_refusee()
    {
        Assert.Equal("WEIGHT_REQUIRED", CodeOf(() => WeightLog.Create(null, SomeDate, null)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Un_poids_nul_ou_negatif_est_refuse(int weight)
    {
        Assert.Equal("WEIGHT_MUST_BE_POSITIVE", CodeOf(() => WeightLog.Create(weight, SomeDate, null)));
        Assert.Equal("WEIGHT_MUST_BE_POSITIVE", CodeOf(() => WeightLog.Create(80m, SomeDate, null).Update(weight, null, null)));
    }

    [Fact]
    public void La_modification_laisse_les_champs_null_inchanges()
    {
        var weightLog = WeightLog.Rehydrate(1, 80m, SomeDate, "matin");

        weightLog.Update(79.5m, null, null);

        Assert.Equal(79.5m, weightLog.Weight);
        Assert.Equal(SomeDate, weightLog.LogDate);
        Assert.Equal("matin", weightLog.Notes);
    }
}
