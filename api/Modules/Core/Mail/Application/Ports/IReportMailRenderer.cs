namespace Tools.Api.Modules.Core.Mail.Application.Ports;

public interface IReportMailRenderer
{
    string RenderHtml(ReportMail report);
}
