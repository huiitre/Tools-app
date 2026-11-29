using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Palworld.Breeding.Application.Ports;
using Tools.Api.Modules.Palworld.Breeding.Application.Views;
using Tools.Api.Modules.Palworld.Breeding.Domain;

namespace Tools.Api.Modules.Palworld.Breeding.Application.Usecases;

internal static class BreedingErrors
{
    public static AppException SpeciesNotFound(long palId) =>
        AppException.NotFound("PALWORLD_SPECIES_NOT_FOUND", $"L'espèce Palworld demandée est introuvable : {palId}");

    public static Gender? ParseGender(string? code)
    {
        try
        {
            return GenderCodes.FromCode(code);
        }
        catch (ArgumentException exception)
        {
            throw AppException.Validation("PALWORLD_GENDER_INVALID", $"{exception.Message} (valeurs acceptées : Male, Female).");
        }
    }
}
