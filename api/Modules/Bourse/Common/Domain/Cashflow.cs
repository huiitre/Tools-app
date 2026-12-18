namespace Tools.Api.Modules.Bourse.Common.Domain;

// Flux d'argent daté, du point de vue de l'investisseur : négatif quand il paie, positif quand il reçoit.
public sealed record Cashflow(DateOnly Date, decimal Amount);
