using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Tools.Api.Modules.Core.Mail.Application;
using Tools.Api.Modules.Core.Mail.Infrastructure;
using Xunit;

namespace Tools.Api.UnitTests.Modules.Core.Mail;

public sealed class HtmlReportMailRendererTests
{
    private sealed class Environment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Production";
        public string ApplicationName { get; set; } = "Tools.Api";
        public string ContentRootPath { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    [Fact]
    public void Rapport_avec_statut_champs_sections_environnement_et_valeurs_echappees()
    {
        var html = new HtmlReportMailRenderer(new Environment()).RenderHtml(new ReportMail(
            "[Tools][EXTRACT] elite_dangerous : Updated",
            ReportStatus.Warning,
            "Données elite_dangerous mises à jour",
            [new ReportField("Extracteur", "elite_dangerous")],
            [new ReportSection("Points à relire (1)", ["Désaccord sur <script>"]), new ReportSection("Vide", [])]));

        Assert.Contains("Attention", html);
        Assert.Contains("Production", html);
        Assert.Contains("elite_dangerous", html);
        Assert.Contains("sur &lt;script&gt;", html);
        Assert.DoesNotContain("<script>", html);
        Assert.Contains("Rien à signaler.", html);
    }
}
