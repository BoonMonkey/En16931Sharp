using System.Xml;
using En16931Sharp.Model;
using En16931Sharp.Parsing;

namespace En16931Sharp.Tests;

public sealed class UblInvoiceParserTests
{
    [Fact]
    public void BaseExample_ParsesAllMajorSections()
    {
        ParsedDocument parsed = ParseExample("base-example.xml");
        Invoice inv = parsed.Invoice;

        Assert.Equal(DocumentKind.Invoice, inv.Kind);
        Assert.Equal("Snippet1", inv.Id);
        Assert.Equal(new DateOnly(2017, 11, 13), inv.IssueDate);
        Assert.Equal("380", inv.TypeCode);
        Assert.Equal("EUR", inv.DocumentCurrencyCode);
        Assert.Equal("0150abc", inv.BuyerReference);

        Assert.Equal("9482348239846", inv.Supplier?.EndpointId);
        Assert.Equal("0088", inv.Supplier?.EndpointSchemeId);
        Assert.Equal("GB1232434", inv.Supplier?.VatId);

        Assert.Equal("SE", inv.Customer?.PostalAddress?.CountryCode);
        Assert.Equal("lj@buyer.se", inv.Customer?.ContactEmail);

        Assert.Single(inv.AllowanceCharges);
        Assert.True(inv.AllowanceCharges[0].IsCharge);
        Assert.Equal(25m, inv.AllowanceCharges[0].Amount?.Value);

        Assert.Single(inv.TaxTotals);
        Assert.Equal(331.25m, inv.TaxTotals[0].TaxAmount?.Value);
        Assert.Single(inv.TaxTotals[0].Subtotals);
        Assert.Equal(1325m, inv.TaxTotals[0].Subtotals[0].TaxableAmount?.Value);

        Assert.Equal(1300m, inv.LegalMonetaryTotal?.LineExtensionAmount?.Value);
        Assert.Equal(1656.25m, inv.LegalMonetaryTotal?.PayableAmount?.Value);

        Assert.NotEmpty(inv.Lines);
        Assert.Equal("1", inv.Lines[0].Id);
        Assert.Equal(7m, inv.Lines[0].Quantity?.Value);
        Assert.Equal("DAY", inv.Lines[0].Quantity?.UnitCode);
        Assert.Equal(2800m, inv.Lines[0].LineExtensionAmount?.Value);

        Assert.Empty(parsed.EmptyElementPaths);
    }

    [Fact]
    public void BaseCreditNote_ParsesCreditNoteKindAndLines()
    {
        ParsedDocument parsed = ParseExample("base-creditnote-correction.xml");
        Invoice cn = parsed.Invoice;

        Assert.Equal(DocumentKind.CreditNote, cn.Kind);
        Assert.Equal("381", cn.TypeCode);
        Assert.NotEmpty(cn.Lines);
        Assert.Empty(parsed.EmptyElementPaths);
    }

    private static ParsedDocument ParseExample(string fileName)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "En16931Sharp.sln")))
        {
            dir = dir.Parent;
        }

        string path = Path.Combine(dir!.FullName, "specs", "peppol-bis-invoice-3", "rules", "examples", fileName);
        using FileStream stream = File.OpenRead(path);
        using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit });

        return UblInvoiceParser.Parse(reader) ?? throw new InvalidOperationException("Failed to parse example.");
    }
}