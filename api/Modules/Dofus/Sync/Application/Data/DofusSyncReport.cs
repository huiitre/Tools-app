using System.Text;

namespace Tools.Api.Modules.Dofus.Sync.Application.Data;

// Résultat d'une étape de la synchronisation : une ligne lisible par ajout, modification ou objet ignoré.
public sealed record SyncReport(string Code, string Label, List<string> Created, List<string> Updated, List<string> Skipped)
{
    public SyncReport(string code, string label, List<string> created, List<string> updated)
        : this(code, label, created, updated, []) { }

    public int TotalChanges => Created.Count + Updated.Count;

    public string ToDetails()
    {
        var details = new StringBuilder();
        if (Created.Count == 0) details.Append("AJOUTS: aucun\n");
        else
        {
            details.Append("AJOUTS:\n");
            Created.ForEach(line => details.Append(" + ").Append(line).Append('\n'));
        }
        details.Append('\n');
        if (Updated.Count == 0) details.Append("MODIFICATIONS: aucune\n");
        else
        {
            details.Append("MODIFICATIONS:\n");
            Updated.ForEach(line => details.Append(" ~ ").Append(line).Append('\n'));
        }
        if (Skipped.Count > 0)
        {
            details.Append("\nIGNORÉS:\n");
            Skipped.ForEach(line => details.Append(" ! ").Append(line).Append('\n'));
        }
        return details.ToString();
    }
}

// Rapport complet renvoyé par la route : un sujet résumé et le détail de chaque étape.
public sealed record DofusSyncResult(string Subject, string Body);
