using Tools.Api.Modules.Core.Realtime.Application;
using Tools.Api.Modules.Core.Realtime.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Ports;
using Tools.Api.Modules.Core.Security.Domain;
using Xunit;

namespace Tools.Api.UnitTests.Modules.Core.Realtime;

public sealed class RealtimeTopicAccessTests
{
    private static readonly RealtimeTopicAccess Access = new([new RealtimeTopic("elite.eddn", ModuleCode.EliteDangerous),
        new RealtimeTopic("elite.admin", ModuleCode.EliteDangerous, RoleCode.Admin)]);

    private static CurrentUser User(RoleCode globalRole, params ModuleCode[] modules) =>
        new(1, globalRole, modules.ToDictionary(module => module, _ => RoleCode.ReadOnly));

    [Fact]
    public void Un_sujet_est_reserve_aux_membres_de_son_module()
    {
        Assert.True(Access.CanFollow("elite.eddn", User(RoleCode.User, ModuleCode.EliteDangerous)));
        Assert.False(Access.CanFollow("elite.eddn", User(RoleCode.Admin, ModuleCode.Dofus)));
        Assert.False(Access.CanFollow("elite.eddn", null));
    }

    [Fact]
    public void Le_role_minimum_se_lit_dans_le_module() =>
        Assert.False(Access.CanFollow("elite.admin", User(RoleCode.Admin, ModuleCode.EliteDangerous)));

    [Fact]
    public void Un_sujet_inconnu_est_refuse() =>
        Assert.False(Access.CanFollow("user:2", User(RoleCode.Admin, ModuleCode.EliteDangerous)));
}
