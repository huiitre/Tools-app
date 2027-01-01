using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.GameTexts.Application.Ports;
using Tools.Api.Modules.EliteDangerous.GameTexts.Domain;

namespace Tools.Api.Modules.EliteDangerous.GameTexts.Application.Usecases;

// Enregistre les textes du jeu rencontrés dans le journal, dans la langue du jeu.
public sealed class LearnGameTextsUseCase(UseCaseAuthorizer authorizer, IGameTextRepository repository) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public Task<int> Execute(string language, IReadOnlyCollection<GameText> texts)
    {
        // « $… » : texte que le jeu n'a pas su traduire.
        if (texts.Any(entry => string.IsNullOrWhiteSpace(entry.Key) || string.IsNullOrWhiteSpace(entry.Text) || entry.Text.StartsWith('$')))
        {
            throw AppException.Validation("GAME_TEXT_INVALID", "Un texte du jeu ou son code est vide ou non traduit.");
        }
        return repository.Learn(language, texts);
    }
}
