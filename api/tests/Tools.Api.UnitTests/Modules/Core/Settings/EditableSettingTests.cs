using System.Text.Json.Nodes;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Core.Settings.Domain;
using Xunit;

namespace Tools.Api.UnitTests.Modules.Core.Settings;

public sealed class EditableSettingTests
{
    private static readonly IntegerSetting SiteSetting = new()
    {
        Code = "elite.test",
        Section = "Test",
        Label = "Test",
        Module = ModuleCode.EliteDangerous,
        AllowedScopes = SettingScopes.WithoutUser,
        MinRole = RoleCode.Admin,
        Min = 1,
        Max = 90,
        Default = 14
    };

    private static SettingAudience Audience(RoleCode? moduleRole, RoleCode globalRole = RoleCode.User) => new(
        7,
        globalRole,
        moduleRole is { } role ? new Dictionary<ModuleCode, RoleCode> { [ModuleCode.EliteDangerous] = role } : new Dictionary<ModuleCode, RoleCode>());

    [Fact]
    public void Un_parametre_du_site_n_est_modifiable_que_par_un_admin_du_module()
    {
        Assert.Null(EditableSetting.For(SiteSetting, [], Audience(RoleCode.Moderator)));
        Assert.Null(EditableSetting.For(SiteSetting, [], Audience(null, RoleCode.Admin)));

        var setting = EditableSetting.For(SiteSetting, [], Audience(RoleCode.Admin));
        Assert.Equal(SettingScope.Global, setting!.Scope);
        Assert.Equal(RoleCode.Admin, setting.MinRole);
    }

    [Fact]
    public void La_valeur_du_site_est_montree_meme_si_une_valeur_de_role_s_applique_a_l_admin()
    {
        SettingValue[] values =
        [
            new(SiteSetting.Code, SettingScope.Global, null, null, JsonValue.Create(20L), false),
            new(SiteSetting.Code, SettingScope.Role, RoleCode.Admin, null, JsonValue.Create(30L), false),
        ];

        Assert.Equal(20, EditableSetting.For(SiteSetting, values, Audience(RoleCode.Admin))!.Value.GetValue<long>());
    }
}
