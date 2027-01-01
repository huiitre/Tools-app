using Tools.Api.Modules.EliteDangerous.GameTexts.Domain;

namespace Tools.Api.Modules.EliteDangerous.GameTexts.Application.Ports;

public interface IGameTextRepository
{
    // Textes hors objets et modules, rendus avec leurs noms par les routes qui les citent ; en anglais si la langue voulue manque.
    Task<List<GameText>> List(string language);

    // Textes lus dans le journal : un texte saisi à la main est remplacé, un texte déjà lu ne l'est pas, un code inconnu est ignoré.
    // Rend le nombre de textes ajoutés ou remplacés.
    Task<int> Learn(string language, IReadOnlyCollection<GameText> texts);
}
