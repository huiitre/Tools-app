namespace Tools.Api.Modules.Bourse.Accounts.Domain;

public enum OperationType
{
    Buy,
    Sell
}

public static class OperationTypes
{
    public static string ToCode(this OperationType type) => type == OperationType.Buy ? "BUY" : "SELL";

    public static OperationType Parse(string code) => code switch
    {
        "BUY" => OperationType.Buy,
        "SELL" => OperationType.Sell,
        _ => throw new InvalidOperationException($"Type d'opération inconnu en base : {code}.")
    };
}

// Montants d'une opération, tous positifs : le sens est donné par le type. Net = argent réellement
// sorti du compte (achat) ou rentré (vente), courtage compris.
public sealed record OperationAmounts(
    decimal Quantity,
    decimal Price,
    decimal GrossAmount,
    decimal Fees,
    decimal NetAmount);

// Opération enregistrée, montants déchiffrés.
public sealed record Operation(
    long Id,
    long InstrumentId,
    OperationType Type,
    DateOnly Date,
    OperationAmounts Amounts);
