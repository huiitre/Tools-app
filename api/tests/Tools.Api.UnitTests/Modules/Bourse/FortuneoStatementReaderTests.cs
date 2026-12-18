using System.IO.Compression;
using System.Text;
using Tools.Api.Modules.Bourse.Accounts.Domain;
using Tools.Api.Modules.Bourse.Imports.Infrastructure.Fortuneo;
using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Xunit;

namespace Tools.Api.UnitTests.Modules.Bourse;

// Données fictives au format exact de l'export Fortuneo (ISO-8859-1, CRLF, `;` final).
public sealed class FortuneoStatementReaderTests
{
    private const string Header = "libellé;Opération;Place;Date;Qté;Prix d'éxé;Montant brut;Courtage/Prélèvement;Montant net;Devise;";

    private static byte[] Csv(params string[] lines) =>
        Encoding.Latin1.GetBytes(string.Join("\r\n", [Header, .. lines]) + "\r\n");

    private static byte[] Zip(byte[] csv)
    {
        using var buffer = new MemoryStream();
        using (var archive = new ZipArchive(buffer, ZipArchiveMode.Create, true))
        {
            using var entry = archive.CreateEntry("HistoriqueOperationsBourse_000_du_01_01_2025_au_01_01_2026.csv").Open();
            entry.Write(csv);
        }
        return buffer.ToArray();
    }

    private static readonly FortuneoStatementReader Reader = new();

    [Fact]
    public void Un_achat_est_lu_en_montants_positifs()
    {
        var lines = Reader.Read(Csv("Mon ETF;Achat Comptant;Euronext Paris;08/06/2026;372.0;6.708;-2495.38;-8.73;-2504.11;EUR;"));

        var line = Assert.Single(lines);
        Assert.Equal(("Mon ETF", OperationType.Buy, new DateOnly(2026, 6, 8)), (line.Label, line.Type, line.Date));
        Assert.Equal(new OperationAmounts(372m, 6.708m, 2495.38m, 8.73m, 2504.11m), line.Amounts);
    }

    [Fact]
    public void Le_zip_telecharge_est_lu_comme_le_csv()
    {
        var csv = Csv("Mon ETF;Achat Comptant;Euronext Paris;08/06/2026;50.0;6.705;-335.25;0.0;-335.25;EUR;");

        Assert.Equal(Reader.Read(csv), Reader.Read(Zip(csv)));
    }

    [Theory]
    [InlineData("Mon ETF;Vente Comptant;Euronext Paris;08/06/2026;1;6;6;0;6;EUR;")]
    [InlineData("Mon ETF;Achat Comptant;Euronext Paris;2026-06-08;1;6;-6;0;-6;EUR;")]
    [InlineData("Mon ETF;Achat Comptant;Euronext Paris;08/06/2026;1;6;-6;0;-6;USD;")]
    [InlineData("Mon ETF;Achat Comptant;Euronext Paris;08/06/2026;abc;6;-6;0;-6;EUR;")]
    [InlineData("Mon ETF;Achat Comptant")]
    public void Une_ligne_inattendue_fait_echouer_toute_la_lecture(string line)
    {
        Assert.Equal("BOURSE_STATEMENT_INVALID", Assert.ThrowsAny<AppException>(() => Reader.Read(Csv(line))).Code);
    }

    [Fact]
    public void Un_autre_fichier_est_refuse()
    {
        var other = Encoding.UTF8.GetBytes("date,montant\r\n2026-01-01,10\r\n");

        Assert.Equal("BOURSE_STATEMENT_INVALID", Assert.ThrowsAny<AppException>(() => Reader.Read(other)).Code);
    }
}
