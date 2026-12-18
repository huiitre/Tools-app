using Tools.Api.Modules.Core.Common.Application.Exceptions;

namespace Tools.Api.Modules.Bourse.Accounts.Domain;

public enum AccountKind
{
    Pea,
    Cto
}

// Compte titres d'un utilisateur chez un courtier. Le numéro de compte n'est jamais conservé.
public sealed class Account
{
    public long? Id { get; }
    public string Broker { get; }
    public AccountKind Kind { get; }
    public string Label { get; }
    public DateOnly OpenedOn { get; }

    private Account(long? id, string broker, AccountKind kind, string label, DateOnly openedOn)
    {
        Id = id;
        Broker = broker;
        Kind = kind;
        Label = label;
        OpenedOn = openedOn;
    }

    public static Account Create(string? broker, string? kind, string? label, DateOnly? openedOn, DateOnly today)
    {
        if (string.IsNullOrWhiteSpace(broker))
            throw AppException.Validation("BOURSE_BROKER_REQUIRED", "Le courtier est obligatoire.");
        if (string.IsNullOrWhiteSpace(label))
            throw AppException.Validation("BOURSE_ACCOUNT_LABEL_REQUIRED", "Le nom du compte est obligatoire.");
        if (label.Trim().Length > 100)
            throw AppException.Validation("BOURSE_ACCOUNT_LABEL_TOO_LONG", "Le nom du compte dépasse 100 caractères.");
        if (openedOn is null)
            throw AppException.Validation("BOURSE_ACCOUNT_OPENED_ON_REQUIRED", "La date d'ouverture est obligatoire.");
        if (openedOn.Value > today)
            throw AppException.Validation("BOURSE_ACCOUNT_OPENED_ON_FUTURE", "La date d'ouverture est dans le futur.");

        return new Account(null, broker.Trim().ToUpperInvariant(), AccountKinds.Parse(kind), label.Trim(), openedOn.Value);
    }

    public static Account Rehydrate(long id, string broker, AccountKind kind, string label, DateOnly openedOn) =>
        new(id, broker, kind, label, openedOn);
}

public static class AccountKinds
{
    public static AccountKind Parse(string? code) => code?.Trim().ToUpperInvariant() switch
    {
        "PEA" => AccountKind.Pea,
        "CTO" => AccountKind.Cto,
        _ => throw AppException.Validation("BOURSE_ACCOUNT_KIND_INVALID", "Type de compte invalide (PEA ou CTO).")
    };

    public static string ToCode(this AccountKind kind) => kind switch
    {
        AccountKind.Pea => "PEA",
        AccountKind.Cto => "CTO",
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };
}
