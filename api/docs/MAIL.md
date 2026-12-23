# Mail

Pour envoyer un email depuis un autre use case, injecter `MailService` puis appeler `Send` :

```csharp
await mailService.Send(
    new SendMailCommand(
        ["user@example.com"],
        "Réinitialisation de votre mot de passe",
        Text: "Voici votre lien : ..."),
    cancellationToken);
```

Les pièces jointes sont facultatives :

```csharp
new MailAttachment("rapport.txt", "text/plain", fileContent)
```

`MailService` contient la validation et dépend du port `IMailSender`. L’implémentation actuelle est SMTP (`SmtpMailSender`). Si le serveur doit un jour utiliser Sendmail, il suffit d’ajouter `SendmailMailSender : IMailSender` et de modifier une ligne d’enregistrement dans `Program.cs`.

## Endpoint pour l’API Java

```text
POST /mail
```

```json
{
  "to": ["user@example.com"],
  "subject": "Rapport Dofus",
  "text": "Le rapport est en pièce jointe.",
  "attachments": [
    {
      "fileName": "report.txt",
      "contentType": "text/plain",
      "contentBase64": "Y29udGVudSBkdSByYXBwb3J0"
    }
  ]
}
```

Les pièces jointes sont toujours envoyées en Base64 : aucun appelant ne transmet donc jamais un chemin de fichier qui ne serait pas accessible depuis le conteneur Core.

`SendMailUseCase` exige le rôle `ADMIN` ou supérieur. Le contrôle est porté par le use case, pas par la route : voir `docs/SECURITY.md`.

Les use cases internes du Core n’utilisent jamais ce use case : ils injectent `MailService` directement et ne passent donc par aucun contrôle de rôle.

## Texte ou HTML

`text` et `html` sont tous deux facultatifs, et **s'excluent** : `SmtpMailSender` construit son
message avec `Body = command.Html ?? command.Text` et `IsBodyHtml = command.Html is not null`.

```json
{ "to": ["user@example.com"], "subject": "Rapport", "text": "Version texte." }
{ "to": ["user@example.com"], "subject": "Rapport", "html": "<p>Version <b>HTML</b>.</p>" }
```

Renseigner les deux n'envoie pas un message multipart avec repli en texte : le HTML gagne et le
texte est ignoré. Un client qui n'affiche pas le HTML n'aura donc rien à afficher. Si le repli
devient nécessaire, c'est `SmtpMailSender` qu'il faut reprendre — en attachant une
`AlternateView` par format — et non l'appelant.

Le HTML part tel quel, sans assainissement ni mise en forme ajoutée : il doit être écrit pour un
client mail (tables, styles inline, largeur bornée), pas pour un navigateur.

## Endpoint de service à service

```text
POST /internal/mail
```

Ancienne URL des services, gardée le temps de leur migration vers les clés d'API (11/11/2026) :
même contrat JSON et **même use case** que `POST /mail` (`SendMailUseCase`) — TECH, ou une clé
d'API portant `core.mail:send` :

```text
X-Api-Key: <clé créée dans l'administration>
```

L'ancien `X-Internal-Token: <INTERNAL_API_TOKEN>` reste accepté pendant la migration. Sans
identifiant : `401` (et non plus `404`). Voir `docs/SECURITY.md`, section « Clés d'API ».

`SendInternalMailUseCase` a été supprimé le 11/11/2026 : avec les scopes, le même use case sert
l'humain et le service.

Les requêtes Bruno correspondantes sont dans `bruno/Tools API Core/Mail/`.

## Configuration SMTP

Les valeurs non sensibles sont versionnées : `Port` et `EnableSsl` dans `appsettings.json`,
`Host` et `FromAddress` dans `appsettings.QA.json` et `appsettings.Production.json`.

Seuls les identifiants viennent de l'environnement, **sous les mêmes noms que l'API Java** :

```yaml
MAIL_USERNAME: "admin@huiitre.fr"
MAIL_PASSWORD: "..."
```

Le compte SMTP est le même pour les deux APIs ; leur donner deux noms de variable pour une
seule valeur ferait perdre du temps à l'exploitation. C'est le choix déjà fait pour
`JWT_SECRET`, `DB_HOST` et `GOOGLE_CLIENT_ID`.

`SmtpMailSender` lit la variable en priorité et retombe sur la section `Mail:Smtp` :

```csharp
private readonly string? username = environment["MAIL_USERNAME"] ?? options.Value.Username;
```

En local, `api/appsettings.Local.json` — non versionné, chargé en option par
`Program.cs` — continue donc de fonctionner sans variable d'environnement.

Si l'un des quatre champs `Host`, `Username`, `Password` ou `FromAddress` manque, tout envoi
échoue avec `503 MAIL_NOT_CONFIGURED`. Les deux flux concernés sont l'inscription et la
demande de réinitialisation de mot de passe.

## Mails de rapport

Les rapports techniques (extracteurs, tâches planifiées) passent par `MailService.SendReport` avec un
`ReportMail` : statut, titre, champs clé : valeur, sections (liste ou bloc préformaté). La mise en page
vient d'un gabarit unique, `HtmlReportMailRenderer` (port `IReportMailRenderer`), repris de
`/usr/local/bin/send-mail-html.sh` du NAS : bandeau huiitre.fr, environnement de l'API, pied de page
daté (heure de Paris). Toutes les valeurs sont échappées.

Destinataire des rapports : `ReportMailTo`, réglage racine de la configuration (`AppOptions`).

Le script du NAS reste utilisé par les scripts qui tournent hors de l'API ; les rapports Tools migrent
vers ce gabarit au fur et à mesure que leurs extracteurs passent dans l'API. Les rapports système du NAS
(disques, ZFS) restent sur le script : ils ne doivent pas dépendre de l'API.
