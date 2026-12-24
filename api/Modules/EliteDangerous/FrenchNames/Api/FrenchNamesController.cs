using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Tools.Api.Modules.EliteDangerous.FrenchNames.Application.Usecases;
using Tools.Api.Modules.EliteDangerous.FrenchNames.Domain;

namespace Tools.Api.Modules.EliteDangerous.FrenchNames.Api;

// Noms français des objets et des modules, appris du journal du jeu.
[ApiController]
[Route("elite-dangerous/french-names")]
public class FrenchNamesController : ControllerBase
{
    // Rejouable : un nom déjà connu n'est jamais remplacé.
    [HttpPut]
    public async Task<FrenchNamesResponse> Learn(
        [FromServices] LearnFrenchNamesUseCase learnFrenchNamesUseCase,
        [Required] FrenchNamesRequest request)
    {
        return new FrenchNamesResponse(
            await learnFrenchNamesUseCase.Execute([.. request.Names.Select(entry => new FrenchName(entry.Symbol, entry.Name))]));
    }
}

public sealed record FrenchNamesRequest([Required, MaxLength(2000)] List<FrenchNameEntry> Names);

public sealed record FrenchNameEntry([Required, MaxLength(100)] string Symbol, [Required, MaxLength(255)] string Name);

// Learned : noms ajoutés, zéro s'ils étaient tous connus.
public sealed record FrenchNamesResponse(int Learned);
