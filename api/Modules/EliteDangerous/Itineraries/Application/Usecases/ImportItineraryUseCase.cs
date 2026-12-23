using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Itineraries.Application.Commands;
using Tools.Api.Modules.EliteDangerous.Itineraries.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Itineraries.Domain;

namespace Tools.Api.Modules.EliteDangerous.Itineraries.Application.Usecases;

public sealed class ImportItineraryUseCase(
    UseCaseAuthorizer authorizer,
    IEnumerable<IRouteImporter> routeImporters,
    IItineraryRepository itineraryRepository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public async Task<List<Guid>> Execute(ImportItineraryCommand command)
    {
        // Le format du fichier appartient à son importeur : le use case ne fait que le choisir.
        var importer = routeImporters.FirstOrDefault(importer => importer.Source == command.Source)
            ?? throw AppException.Validation(
                "ITINERARY_UNKNOWN_SOURCE",
                $"La source « {command.Source} » n'est pas reconnue.");

        var routes = importer.Parse(command.FileContent, command.FileName);
        var name = await ResolveName(command.Name, command.FileName);

        var itineraries = routes
            .Select((route, index) => Itinerary.Create(
                route.RouteData,
                routes.Count > 1 ? $"{name} ({index + 1}/{routes.Count})" : name,
                command.Source,
                route.Type))
            .ToList();

        return await itineraryRepository.SaveAll(CurrentUser.UserId, itineraries);
    }

    // Le nom est facultatif : à défaut, le fichier le donne, et sinon on numérote.
    private async Task<string> ResolveName(string? providedName, string? fileName)
    {
        if (!string.IsNullOrWhiteSpace(providedName))
        {
            return providedName.Trim();
        }

        if (!string.IsNullOrWhiteSpace(fileName))
        {
            var baseName = Path.GetFileNameWithoutExtension(fileName);

            if (!string.IsNullOrWhiteSpace(baseName))
            {
                return baseName;
            }
        }

        var count = await itineraryRepository.CountByUserId(CurrentUser.UserId);

        return $"Itinéraire #{count + 1}";
    }
}
