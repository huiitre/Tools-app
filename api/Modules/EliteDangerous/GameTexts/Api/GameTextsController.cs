using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Tools.Api.Modules.EliteDangerous.GameTexts.Application.Usecases;
using Tools.Api.Modules.EliteDangerous.GameTexts.Domain;

namespace Tools.Api.Modules.EliteDangerous.GameTexts.Api;

// Textes du jeu par code et par langue : lus par le front, appris du journal.
[ApiController]
[Route("elite-dangerous/game-texts/{language:length(2)}")]
public class GameTextsController : ControllerBase
{
    [HttpGet]
    public Task<List<GameText>> List([FromServices] ListGameTextsUseCase listGameTextsUseCase, string language) =>
        listGameTextsUseCase.Execute(language);

    // Rejouable : un texte déjà lu dans un journal n'est jamais remplacé.
    [HttpPut]
    public async Task<LearnedGameTextsResponse> Learn(
        [FromServices] LearnGameTextsUseCase learnGameTextsUseCase, string language, [Required] GameTextsRequest request) =>
        new(await learnGameTextsUseCase.Execute(language, [.. request.Texts.Select(entry => new GameText(entry.Key, entry.Text))]));
}

public sealed record GameTextsRequest([Required, MaxLength(2000)] List<GameTextEntry> Texts);

public sealed record GameTextEntry([Required, MaxLength(150)] string Key, [Required, MaxLength(255)] string Text);

// Learned : textes ajoutés ou remplacés, zéro s'ils étaient tous connus.
public sealed record LearnedGameTextsResponse(int Learned);
