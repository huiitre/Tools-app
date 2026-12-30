using Tools.Api.Modules.Core.Security.Domain;

namespace Tools.Api.Modules.Core.Settings.Domain;

// Les paramètres qui existent. C'est **la** source de vérité : une ligne de
// `tools_core.setting_value` dont le code n'apparaît pas ici est ignorée, jamais une erreur.
//
// Le catalogue est en dur, et pas en base, pour une raison simple : un paramètre n'existe que
// parce qu'un bout de code le lit. En créer un depuis une interface donnerait une ligne que
// rien ne consomme ; en supprimer une laisserait le code qui la lit retomber en silence sur son
// défaut. Ici, supprimer une définition fait échouer la compilation à l'endroit qui s'en
// servait. Ajouter un paramètre = un commit, jamais une migration.
public static class SettingCatalog
{
    // Les définitions sont des champs **nommés**, pas des entrées anonymes dans une liste.
    // C'est ce qui permet à un use case d'écrire `settings.Get(SettingCatalog.Ui.CompactMode)`
    // sans jamais citer le code du paramètre : pas de faute de frappe possible, le type de la
    // valeur est connu à la compilation, et supprimer une définition casse le build à l'endroit
    // qui la lisait — au lieu de retomber en silence sur un défaut.

    public static class Ui
    {
        public static readonly ChoiceSetting Theme = new()
        {
            Code = "ui.theme",
            Section = "Affichage",
            Label = "Thème",
            AllowedScopes = SettingScopes.All,
            MinRole = RoleCode.ReadOnly,
            Options = ["light", "dark"],
            Default = "dark"
        };

        public static readonly BooleanSetting CompactMode = new()
        {
            Code = "ui.compactMode",
            Section = "Affichage",
            Label = "Affichage compact",
            AllowedScopes = SettingScopes.All,
            MinRole = RoleCode.ReadOnly,
            Default = false
        };

        public static readonly IntegerSetting PageSize = new()
        {
            Code = "ui.pageSize",
            Section = "Affichage",
            Label = "Lignes par page",
            AllowedScopes = SettingScopes.All,
            MinRole = RoleCode.User,
            Min = 10,
            Max = 200,
            Default = 25
        };
    }

    // Paramètres d'arrivée des comptes. Ils ne déclarent que `Global` : ils gouvernent qui peut
    // entrer, une question qui ne se pose pas par utilisateur.
    //
    // Leurs valeurs par défaut décrivent le comportement **actuel** du site, et c'est
    // délibéré : un déploiement qui embarque ces définitions ne doit rien changer tant que
    // personne n'a rien réglé.
    public static class Auth
    {
        // Ferme `/auth/register` et la création de compte au premier login Google. Les deux,
        // sans quoi la porte reste ouverte du côté Google.
        public static readonly BooleanSetting RegistrationEnabled = new()
        {
            Code = "auth.registrationEnabled",
            Section = "Inscription",
            Label = "Inscriptions ouvertes",
            AllowedScopes = SettingScopes.GlobalOnly,
            MinRole = RoleCode.Admin,
            Default = true
        };

        // Le compte reste inactif après confirmation de l'adresse : un administrateur l'active
        // depuis le tableau d'administration. L'approbation n'a pas d'état propre — activer le
        // compte *est* l'approbation.
        public static readonly BooleanSetting AdminApprovalRequired = new()
        {
            Code = "auth.adminApprovalRequired",
            Section = "Inscription",
            Label = "Activation des comptes par un administrateur",
            AllowedScopes = SettingScopes.GlobalOnly,
            MinRole = RoleCode.Admin,
            Default = true
        };
    }

    public static class EliteDangerous
    {
        // Fleet carrier : chacun règle le sien. La vérification du solde se fait toujours ; le premier ne coupe que l'envoi.
        public static readonly BooleanSetting CarrierBalanceAlert = new()
        {
            Code = "elite.carrierBalanceAlert",
            Section = "Fleet carrier",
            Label = "Me notifier quand le solde est sous le seuil",
            Description = "Chaque jeudi midi, tant que le solde est trop bas. Sans notification, la page Fleet carrier le signale quand même.",
            Module = ModuleCode.EliteDangerous,
            AllowedScopes = SettingScopes.All,
            MinRole = RoleCode.User,
            Default = true
        };

        // En mois d'entretien restant en banque.
        public static readonly IntegerSetting CarrierBalanceThresholdMonths = new()
        {
            Code = "elite.carrierBalanceThresholdMonths",
            Section = "Fleet carrier",
            Label = "Seuil d'alerte, en mois d'entretien",
            Description = "Alerte quand la banque du carrier ne couvre plus ce nombre de mois d'entretien.",
            Module = ModuleCode.EliteDangerous,
            AllowedScopes = SettingScopes.All,
            MinRole = RoleCode.User,
            Min = 1,
            Max = 60,
            Default = 6
        };

        // Coupe l'écoute du serveur pour tout le monde. Sans effet là où la configuration l'interdit déjà (QA).
        public static readonly BooleanSetting EddnListening = new()
        {
            Code = "elite.eddnListening",
            Section = "EDDN",
            Label = "Écouter EDDN sur le serveur",
            Description = "Reçoit en direct les données que les joueurs partagent. Vaut pour tout le monde, pris en compte en quelques secondes. Toujours coupé en QA.",
            Module = ModuleCode.EliteDangerous,
            AllowedScopes = SettingScopes.GlobalOnly,
            MinRole = RoleCode.Admin,
            Default = true
        };

        // En jours, celui en cours compris.
        public static readonly IntegerSetting PowerplayRetentionDays = new()
        {
            Code = "elite.powerplayRetentionDays",
            Section = "EDDN",
            Label = "Conservation des relevés Powerplay, en jours",
            Description = "Un relevé par système et par jour. Les plus vieux sont supprimés chaque jour ; le dernier état de chaque système est toujours gardé.",
            Module = ModuleCode.EliteDangerous,
            AllowedScopes = SettingScopes.GlobalOnly,
            MinRole = RoleCode.Admin,
            Min = 1,
            Max = 365,
            Default = 14
        };
    }

    // Le recensement. Toute définition déclarée au-dessus doit figurer ici, sinon elle n'est ni
    // servie au frontend ni lisible en base — un test le vérifie par réflexion.
    public static readonly IReadOnlyList<SettingDefinition> All =
    [
        Ui.Theme,
        Ui.CompactMode,
        Ui.PageSize,
        Auth.RegistrationEnabled,
        Auth.AdminApprovalRequired,
        EliteDangerous.CarrierBalanceThresholdMonths,
        EliteDangerous.CarrierBalanceAlert,
        EliteDangerous.EddnListening,
        EliteDangerous.PowerplayRetentionDays
    ];

    // Index par code, codes historiques compris : une valeur écrite sous un ancien code reste
    // lue par la définition qui l'a remplacé.
    private static readonly IReadOnlyDictionary<string, SettingDefinition> ByCode = BuildIndex();

    public static SettingDefinition? Find(string code) =>
        ByCode.TryGetValue(code, out var definition) ? definition : null;

    // Tous les codes à interroger en base pour couvrir le catalogue, anciens codes inclus.
    public static IReadOnlyList<string> AllStoredCodes { get; } = [.. ByCode.Keys];

    // Les incohérences se constatent au démarrage, pas en production. Un catalogue invalide
    // empêche l'application de démarrer : c'est une erreur de programmation, elle doit se voir
    // au premier lancement et non le jour où quelqu'un ouvre ses réglages.
    private static Dictionary<string, SettingDefinition> BuildIndex()
    {
        var index = new Dictionary<string, SettingDefinition>(StringComparer.Ordinal);

        foreach (var definition in All)
        {
            if (definition.AllowedScopes.Count == 0)
            {
                throw new InvalidOperationException(
                    $"Paramètre '{definition.Code}' : aucune portée autorisée, il ne pourrait jamais recevoir de valeur.");
            }

            // Fixer la valeur du site sans pouvoir régler la sienne n'a pas de sens : les deux
            // seuils sont ordonnés.
            if (!definition.MinRoleToAdminister.HasAtLeast(definition.MinRole))
            {
                throw new InvalidOperationException(
                    $"Paramètre '{definition.Code}' : MinRoleToAdminister ({definition.MinRoleToAdminister}) est sous MinRole ({definition.MinRole}).");
            }

            // Le défaut du catalogue doit satisfaire ses propres contraintes, sinon la valeur
            // de repli est elle-même invalide et le paramètre n'a aucune valeur sûre.
            if (!definition.Accepts(definition.DefaultValue))
            {
                throw new InvalidOperationException(
                    $"Paramètre '{definition.Code}' : la valeur par défaut ne satisfait pas ses propres contraintes.");
            }

            foreach (var code in definition.AllCodes)
            {
                // Deux définitions sur un même code, c'est un paramètre qui en écrase un autre
                // sans que rien ne le signale.
                if (!index.TryAdd(code, definition))
                {
                    throw new InvalidOperationException(
                        $"Code de paramètre en double : '{code}'.");
                }
            }
        }

        return index;
    }
}
