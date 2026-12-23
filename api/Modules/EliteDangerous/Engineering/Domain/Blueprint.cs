namespace Tools.Api.Modules.EliteDangerous.Engineering.Domain;

// Plan d'ingénieur ou expérimental d'un type de module, tiré des données de référence.
// Un expérimental n'a qu'une entrée dans Grades, de grade nul.
public sealed record Blueprint(string Target, string Name, bool Experimental, List<string> JournalCodes, List<BlueprintGrade> Grades);

public sealed record BlueprintGrade(int? Grade, List<BlueprintIngredient> Ingredients, List<string> Engineers, List<BlueprintEffect> Effects);

// NameFr : nom appris du journal, absent tant que le commandant n'a jamais vu l'objet en jeu.
public sealed record BlueprintIngredient(string Symbol, string Name, string? NameFr, string Family, int? Grade, int Count);

public sealed record BlueprintEffect(string Property, string Value, bool IsGood);
