using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Extractors.Application.Data;
using Tools.Api.Modules.Core.Extractors.Application.Services;
using Tools.Api.Modules.Core.Extractors.Domain;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;

namespace Tools.Api.Modules.Core.Extractors.Application.Usecases;

// Lancement manuel d'un extracteur : TECH au minimum, ou clé d'API core.extractors:run. force relance l'extraction même sans source changée.
public sealed class RunExtractorUseCase(
    UseCaseAuthorizer authorizer,
    ExtractionRunner runner) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.Tech;
    protected override ApiKeyScope? RequiredScope => ApiKeyScope.CoreExtractorRun;

    public Task<ExtractionReport> Execute(string code, bool force)
    {
        var extractor = ExtractorCodes.Parse(code)
            ?? throw AppException.NotFound("EXTRACTOR_NOT_FOUND", $"Aucun extracteur {code}.");
        return runner.Run(extractor, force);
    }
}
