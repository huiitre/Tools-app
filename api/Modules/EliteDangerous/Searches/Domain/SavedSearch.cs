using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Tools.Api.Modules.Core.Common.Application.Exceptions;

namespace Tools.Api.Modules.EliteDangerous.Searches.Domain;

// Recherche à enregistrer : celle d'un utilisateur, ou une recherche système (UserId nul), visible par tous.
public sealed partial class SavedSearch
{
    private const int MaxNameLength = 100;
    private const int MaxCodeLength = 50;

    public long? UserId { get; }
    public string? Code { get; }
    public string Name { get; }
    public string Type => SearchType.Bodies;
    public BodySearchCriteria Criteria { get; }

    private SavedSearch(long? userId, string? code, string name, BodySearchCriteria criteria)
    {
        criteria.Validate();
        UserId = userId;
        Code = code;
        Name = name;
        Criteria = criteria;
    }

    public static SavedSearch ForUser(long userId, string name, BodySearchCriteria criteria) =>
        new(userId, null, ValidName(name), criteria);

    // Le code vient du premier nom donné et ne change plus : les boutons du site s'en servent.
    public static SavedSearch ForSystem(string name, BodySearchCriteria criteria) =>
        new(null, CodeOf(ValidName(name)), ValidName(name), criteria.WithoutEndpoints());

    private static string ValidName(string name)
    {
        var trimmed = name.Trim();
        return trimmed.Length is > 0 and <= MaxNameLength
            ? trimmed
            : throw AppException.Validation("SEARCH_NAME_INVALID", $"Le nom est obligatoire, {MaxNameLength} caractères au plus.");
    }

    // « Exobiologie Stratum » devient « exobiologie-stratum ».
    private static string CodeOf(string name)
    {
        var letters = name.ToLowerInvariant().Normalize(NormalizationForm.FormD)
            .Where(letter => CharUnicodeInfo.GetUnicodeCategory(letter) != UnicodeCategory.NonSpacingMark);
        var code = NotCode().Replace(string.Concat(letters), "-");
        code = code[..Math.Min(code.Length, MaxCodeLength)].Trim('-');
        return code.Length > 0
            ? code
            : throw AppException.Validation("SEARCH_NAME_INVALID", "Le nom doit contenir au moins une lettre ou un chiffre.");
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NotCode();
}

// Ce qu'une recherche enregistrée cherche.
public static class SearchType
{
    public const string Bodies = "BODIES";
}
