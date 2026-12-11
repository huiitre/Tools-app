using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Dofus.Almanax.Application.Ports;
using Tools.Api.Modules.Dofus.Almanax.Application.Views;
using Tools.Api.Modules.Dofus.Almanax.Domain;

namespace Tools.Api.Modules.Dofus.Almanax.Application.Usecases;

// Calendrier d'aujourd'hui (date UTC) à dans deux ans inclus ; un jour sans almanax est absent.
public sealed class GetAlmanaxCalendarUseCase(
    UseCaseAuthorizer authorizer,
    IAlmanaxReader almanaxReader
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.Dofus;

    public async Task<List<AlmanaxView>> Execute()
    {
        var entries = await almanaxReader.FindAll();
        var start = DateOnly.FromDateTime(DateTime.UtcNow);
        var end = start.AddYears(2);

        var days = new List<(DateOnly Date, AlmanaxEntry Almanax)>();
        for (var date = start; date <= end; date = date.AddDays(1))
        {
            if (AlmanaxCalendar.BestFor(date, entries) is { } almanax) days.Add((date, almanax));
        }

        var items = await almanaxReader.FindDofus3Items(days.Select(day => day.Almanax.ItemId).Distinct().ToList());
        return days.Select(day => new AlmanaxView(
            day.Almanax.Id, day.Almanax.Name, day.Almanax.Description, day.Date, items[day.Almanax.ItemId], day.Almanax.ItemQuantity)).ToList();
    }
}
