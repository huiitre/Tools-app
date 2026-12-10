using Tools.Api.Modules.Dofus.Items.Infrastructure;
using Xunit;

namespace Tools.Api.UnitTests.Modules.Dofus;

public sealed class JavaHashMapOrderTests
{
    [Fact]
    public void Les_zones_a_egalite_sortent_dans_l_ordre_de_l_api_java()
    {
        // Objet 20465 (Dofus 3) : zones « aire-sous-zone » dans l'ordre SQL, une ligne par monstre.
        (string Key, int Monsters)[] sqlZones =
        [
            ("1-138", 3), ("1-10", 10), ("1-86", 2), ("12-42", 12), ("5-20", 10),
            ("7-407", 12), ("7-405", 12), ("7-406", 12), ("7-408", 12),
            ("9-409", 12), ("9-411", 12), ("9-410", 12), ("9-412", 12),
        ];
        var rows = sqlZones.SelectMany(zone => Enumerable.Repeat(zone.Key, zone.Monsters)).ToList();

        var order = JavaHashMapOrder.Of(rows);
        var displayed = sqlZones
            .OrderByDescending(zone => zone.Monsters)
            .ThenBy(zone => order.IndexOf(zone.Key))
            .Select(zone => zone.Key);

        // Relevé sur la réponse de l'API Java.
        Assert.Equal(
            ["12-42", "9-410", "9-409", "9-411", "7-406", "9-412", "7-407", "7-408", "7-405", "1-10", "5-20", "1-138", "1-86"],
            displayed);
    }
}
