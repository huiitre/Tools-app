namespace Tools.Api.Modules.Dofus.Items.Infrastructure;

// ponytail: reproduit l'ordre d'itération d'une HashMap<String, …> Java remplie par compute() ligne à ligne, seul départage des zones de farm à égalité dans l'API Java ; à remplacer par un tri métier quand l'identité avec Java ne comptera plus.
public static class JavaHashMapOrder
{
    // Clés distinctes, dans l'ordre où Java les itère ; rowKeys = une clé par ligne lue, doublons compris.
    public static List<string> Of(IReadOnlyList<string> rowKeys)
    {
        // compute() n'agrandit la table (16 cases, ×2 au-delà de 75 %) qu'au début de l'appel suivant.
        var capacity = 16;
        var insertionOrder = new Dictionary<string, int>();
        foreach (var key in rowKeys)
        {
            if (insertionOrder.Count > capacity * 3 / 4) capacity *= 2;
            insertionOrder.TryAdd(key, insertionOrder.Count);
        }

        // Par case, puis la dernière clé insérée en premier : compute() ajoute en tête de case.
        return insertionOrder.Keys
            .OrderBy(key => SpreadHash(key) & (capacity - 1))
            .ThenByDescending(key => insertionOrder[key])
            .ToList();
    }

    // String.hashCode() puis HashMap.hash() de Java.
    private static int SpreadHash(string key)
    {
        var hash = 0;
        foreach (var character in key) hash = unchecked(31 * hash + character);
        return hash ^ (int)((uint)hash >> 16);
    }
}
