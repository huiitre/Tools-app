using System.IO.Compression;
using System.Text;
using Tools.Api.Modules.EliteDangerous.Eddn.Application.Services;
using Tools.Api.Modules.EliteDangerous.Eddn.Domain;
using Tools.Api.Modules.EliteDangerous.Eddn.Infrastructure;
using Xunit;

namespace Tools.Api.UnitTests.Modules.EliteDangerous;

public sealed class EddnTests
{
    private static readonly DateTime Now = new(2026, 12, 30, 12, 0, 0, DateTimeKind.Utc);

    private static byte[] Compress(byte[] content)
    {
        using var output = new MemoryStream();
        using (var zlib = new ZLibStream(output, CompressionLevel.Fastest)) zlib.Write(content);
        return output.ToArray();
    }

    private static EddnMessage? Read(string schema, string gameVersion) =>
        EddnMessageReader.Read(Compress(Encoding.UTF8.GetBytes(
            $$"""{ "$schemaRef": "https://eddn.edcd.io/schemas/{{schema}}", "header": { "gameversion": "{{gameVersion}}" }, "message": { "event": "FSDJump" } }""")));

    [Fact]
    public void Le_type_donne_l_evenement_pour_le_journal_seulement()
    {
        Assert.Equal("journal/FSDJump", Read("journal/1", "4.5.0.2")!.Type);
        Assert.Equal("commodity", Read("commodity/3", "CAPI-Live-market")!.Type);
    }

    [Theory]
    [InlineData("journal/1", "4.5.0.2", true)]
    [InlineData("commodity/3", "CAPI-Live-market", true)]
    [InlineData("journal/1", "3.8.0.1400", false)]
    [InlineData("commodity/3", "CAPI-Legacy-market", false)]
    [InlineData("journal/1", "", false)]
    [InlineData("journal/1/test", "4.5.0.2", false)]
    public void Seuls_les_vrais_messages_du_jeu_actuel_sont_gardes(string schema, string gameVersion, bool usable) =>
        Assert.Equal(usable, Read(schema, gameVersion)!.IsUsable);

    [Fact]
    public void Un_message_casse_ou_trop_gros_est_illisible()
    {
        Assert.Null(EddnMessageReader.Read([1, 2, 3]));
        Assert.Null(EddnMessageReader.Read(Compress("pas du json"u8.ToArray())));
        Assert.Null(EddnMessageReader.Read(Compress("""{"header":{}}"""u8.ToArray())));
        Assert.Null(EddnMessageReader.Read(Compress("""{"$schemaRef":"https://eddn.edcd.io/schemas/journal/1","message":[]}"""u8.ToArray())));
        Assert.Null(EddnMessageReader.Read(Compress(new byte[EddnMessageReader.MaxJsonBytes + 1])));
    }

    [Fact]
    public void L_activite_compte_par_type_et_sur_la_derniere_minute()
    {
        var activity = new EddnActivity();
        activity.Start(Now);
        activity.Record(new EddnMessage("journal", "FSDJump", "4.5.0.2", false, default), Now);
        activity.Record(new EddnMessage("journal", "FSDJump", "4.5.0.2", false, default), Now.AddSeconds(50));
        activity.Record(null, Now.AddSeconds(55));

        var status = activity.Read(true, Now.AddSeconds(70));

        Assert.True(status.Listening);
        Assert.Equal(2, status.MessagesLastMinute);
        Assert.Equal(3, status.Received);
        Assert.Equal(1, status.Ignored);
        Assert.Equal(2, status.ReceivedByType["journal/FSDJump"]);
        Assert.Equal(Now.AddSeconds(55), status.LastMessageAt);

        activity.Stop();
        Assert.False(activity.Read(true, Now.AddSeconds(200)).Listening);
        Assert.Equal(0, activity.Read(true, Now.AddSeconds(200)).MessagesLastMinute);
    }

    [Fact]
    public void La_courbe_garde_les_dix_dernieres_minutes()
    {
        var activity = new EddnActivity();
        activity.Record(null, Now);
        for (var tick = 0; tick < 130; tick++) activity.Sample(Now.AddSeconds(5 * tick));

        var history = activity.ReadRate(true, Now.AddMinutes(11)).History;

        Assert.Equal(120, history.Count);
        // Un message compte pendant une minute, soit 13 relevés, dont 10 déjà sortis de la courbe.
        Assert.Equal(3, history.Sum());
    }
}
