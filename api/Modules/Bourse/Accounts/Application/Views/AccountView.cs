using Tools.Api.Modules.Bourse.Accounts.Domain;

namespace Tools.Api.Modules.Bourse.Accounts.Application.Views;

public sealed record AccountView(long Id, string Broker, string Kind, string Label, DateOnly OpenedOn)
{
    public static AccountView From(Account account) =>
        new(account.Id!.Value, account.Broker, account.Kind.ToCode(), account.Label, account.OpenedOn);
}

public sealed record OperationView(
    long Id,
    long InstrumentId,
    string InstrumentName,
    string Type,
    DateOnly Date,
    decimal Quantity,
    decimal Price,
    decimal GrossAmount,
    decimal Fees,
    decimal NetAmount);
