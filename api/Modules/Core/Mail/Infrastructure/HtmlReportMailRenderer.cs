using System.Net;
using System.Text;
using Tools.Api.Modules.Core.Mail.Application;
using Tools.Api.Modules.Core.Mail.Application.Ports;

namespace Tools.Api.Modules.Core.Mail.Infrastructure;

// Gabarit repris de send-mail-html.sh du NAS (bandeau huiitre.fr, pied de page), avec statut en couleur, champs et sections.
// Tableaux et styles en ligne : seule mise en page que respectent tous les clients mail.
public sealed class HtmlReportMailRenderer(IHostEnvironment environment) : IReportMailRenderer
{
    private const string Font = "font-family:'Courier New',monospace;";
    private static readonly TimeZoneInfo Paris = TimeZoneInfo.FindSystemTimeZoneById("Europe/Paris");

    public string RenderHtml(ReportMail report)
    {
        var (color, background, label) = report.Status switch
        {
            ReportStatus.Success => ("#15803d", "#dcfce7", "Succès"),
            ReportStatus.Warning => ("#b45309", "#fef3c7", "Attention"),
            ReportStatus.Error => ("#b91c1c", "#fee2e2", "Erreur"),
            _ => ("#4338ca", "#e0e7ff", "Info")
        };
        var date = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Paris).ToString("dd/MM/yyyy HH:mm:ss");

        var body = new StringBuilder();
        body.Append($"""<div style="{Font}font-size:11px;font-weight:700;color:{color};background-color:{background};display:inline-block;padding:4px 10px;border-radius:999px;text-transform:uppercase;letter-spacing:0.08em;">{label}</div>""");
        body.Append($"""<h1 style="{Font}font-size:17px;font-weight:700;color:#1a1a2e;margin:14px 0 18px;">{E(report.Title)}</h1>""");

        if (report.Fields.Count > 0)
        {
            body.Append("""<table cellpadding="0" cellspacing="0" border="0" style="margin-bottom:8px;">""");
            foreach (var field in report.Fields)
            {
                body.Append($"""<tr><td style="{Font}font-size:12px;font-weight:700;color:#1a1a2e;padding:3px 16px 3px 0;vertical-align:top;white-space:nowrap;">{E(field.Label)}</td><td style="{Font}font-size:12px;color:#33334d;padding:3px 0;">{E(field.Value)}</td></tr>""");
            }
            body.Append("</table>");
        }

        foreach (var section in report.Sections)
        {
            body.Append($"""<div style="border-top:1px solid #dddde8;margin:18px 0 10px;"></div><div style="{Font}font-size:12px;font-weight:700;color:#1a1a2e;margin-bottom:8px;">{E(section.Title)}</div>""");
            if (section.Lines.Count == 0)
            {
                body.Append($"""<div style="{Font}font-size:12px;color:#9999bb;">Rien à signaler.</div>""");
            }
            else if (section.Preformatted)
            {
                body.Append($"""<pre style="{Font}font-size:11px;color:#33334d;background-color:#f5f5fa;border-radius:8px;padding:12px 14px;margin:0;white-space:pre-wrap;word-break:break-word;">{E(string.Join('\n', section.Lines))}</pre>""");
            }
            else
            {
                body.Append("""<ul style="margin:0;padding-left:18px;">""");
                foreach (var line in section.Lines)
                {
                    body.Append($"""<li style="{Font}font-size:12px;color:#33334d;padding:2px 0;">{E(line)}</li>""");
                }
                body.Append("</ul>");
            }
        }

        return $"""
            <!DOCTYPE html>
            <html lang="fr">
            <head><meta charset="UTF-8"><meta name="viewport" content="width=device-width, initial-scale=1.0"><title>{E(report.Subject)}</title></head>
            <body style="margin:0;padding:0;background-color:#f0f0f5;">
            <table width="100%" cellpadding="0" cellspacing="0" border="0" style="background-color:#f0f0f5;"><tr><td style="padding:30px 20px;">
            <table width="100%" cellpadding="0" cellspacing="0" border="0" style="background-color:#ffffff;border:1px solid #dddde8;border-radius:12px;overflow:hidden;width:100%;">
              <tr><td height="3" style="background-color:{color};font-size:0;line-height:0;">&nbsp;</td></tr>
              <tr><td style="padding:22px 32px;border-bottom:1px solid #dddde8;">
                <table width="100%" cellpadding="0" cellspacing="0" border="0"><tr>
                  <td style="vertical-align:middle;"><table cellpadding="0" cellspacing="0" border="0"><tr>
                    <td width="38" height="38" style="background:linear-gradient(135deg,#6366f1,#a78bfa);background-color:#6366f1;border-radius:8px;text-align:center;vertical-align:middle;width:38px;height:38px;"><span style="{Font}font-size:15px;font-weight:700;color:#ffffff;line-height:38px;">H</span></td>
                    <td width="14" style="width:14px;">&nbsp;</td>
                    <td style="vertical-align:middle;"><span style="{Font}font-size:15px;font-weight:600;color:#1a1a2e;">huiitre<span style="color:#6366f1;">.fr</span></span></td>
                  </tr></table></td>
                  <td style="text-align:right;vertical-align:middle;">
                    <div style="{Font}font-size:10px;color:#7777aa;text-transform:uppercase;letter-spacing:0.1em;">Tools API</div>
                    <div style="{Font}font-size:12px;color:#6366f1;margin-top:3px;">{E(environment.EnvironmentName)}</div>
                  </td>
                </tr></table>
              </td></tr>
              <tr><td style="padding:28px 32px;">{body}</td></tr>
              <tr><td style="padding:16px 32px;background-color:#e8e8f0;border-top:1px solid #dddde8;">
                <table width="100%" cellpadding="0" cellspacing="0" border="0"><tr>
                  <td style="{Font}font-size:11px;color:#9999bb;">huiitre<span style="color:#6366f1;">.fr</span> — Tools</td>
                  <td style="text-align:right;{Font}font-size:10px;color:#9999bb;">{date} · Message automatique</td>
                </tr></table>
              </td></tr>
            </table>
            </td></tr></table>
            </body>
            </html>
            """;
    }

    private static string E(string value) => WebUtility.HtmlEncode(value);
}
