# Core / Mail

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  InternalMailController["InternalMailController"]
  MailController["MailController"]
  SendMailAttachmentRequest["SendMailAttachmentRequest"]
  SendMailRequest["SendMailRequest"]
  end
  subgraph Application
  IMailSender(["IMailSender"])
  IReportMailRenderer(["IReportMailRenderer"])
  MailAttachment["MailAttachment"]
  MailService["MailService"]
  ReportField["ReportField"]
  ReportMail["ReportMail"]
  ReportSection["ReportSection"]
  ReportStatus["ReportStatus"]
  SendMailCommand["SendMailCommand"]
  SendMailUseCase["SendMailUseCase"]
  end
  subgraph Infrastructure
  HtmlReportMailRenderer["HtmlReportMailRenderer"]
  SmtpMailOptions["SmtpMailOptions"]
  SmtpMailSender["SmtpMailSender"]
  end
  subgraph Autre
  MailModule["MailModule"]
  end
  HtmlReportMailRenderer -.-> IReportMailRenderer
  InternalMailController --> SendMailUseCase
  MailController --> SendMailUseCase
  MailService --> IMailSender
  MailService --> IReportMailRenderer
  ReportMail --> ReportField
  ReportMail --> ReportSection
  ReportMail --> ReportStatus
  SendMailUseCase --> MailService
  SmtpMailSender --> SmtpMailOptions
  SmtpMailSender -.-> IMailSender
```
