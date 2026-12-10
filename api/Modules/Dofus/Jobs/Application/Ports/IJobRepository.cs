using Tools.Api.Modules.Dofus.Jobs.Application.Views;

namespace Tools.Api.Modules.Dofus.Jobs.Application.Ports;

public interface IJobRepository
{
    // Triés par nom.
    Task<List<JobView>> FindAllByGameVersionId(int gameVersionId);
}
