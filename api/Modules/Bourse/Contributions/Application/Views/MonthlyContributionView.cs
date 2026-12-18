using Tools.Api.Modules.Bourse.Analysis.Application.Views;

namespace Tools.Api.Modules.Bourse.Contributions.Application.Views;

public sealed record MonthlyContributionView(InstrumentRefView Instrument, decimal MonthlyAmount);
