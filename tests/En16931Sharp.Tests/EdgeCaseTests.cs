using System.Globalization;
using System.Text;
using System.Xml.Linq;
using En16931Sharp.Validation;

namespace En16931Sharp.Tests;

public sealed class EdgeCaseTests
{
    private static readonly XNamespace Ubl = "urn:oasis:names:specification:ubl:schema:xsd:Invoice-2";
    private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";
    private static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";

    [Theory]
    [InlineData("<Foo/>")]
    [InlineData("<Order xmlns=\"urn:oasis:names:specification:ubl:schema:xsd:Order-2\"><ID>1</ID></Order>")]
    [InlineData("<html><body>Not an invoice</body></html>")]
    public void NonUblRootElement_FailsWithUblRootError(string xml)
    {
        InvoiceValidationResult result = InvoiceValidator.Validate(xml);

        Assert.False(result.IsValid);
        Assert.Null(result.Invoice);
        Assert.Contains(result.Errors, e => e.RuleId == "UBL-ROOT");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   \r\n\t  ")]
    [InlineData("{\"invoice\": \"json-not-xml\"}")]
    [InlineData("%PDF-1.7 binary garbage")]
    public void EmptyOrNonXmlInput_ReturnsXmlSyntaxErrorWithoutThrowing(string input)
    {
        InvoiceValidationResult result = InvoiceValidator.Validate(input);

        Assert.False(result.IsValid);
        Assert.Null(result.Invoice);
        Assert.Contains(result.Errors, e => e.RuleId == "XML-SYNTAX");
    }

    [Fact]
    public void XxeDtdPayload_IsRejectedSafely()
    {
        const string xxe = """
            <?xml version="1.0" encoding="UTF-8"?>
            <!DOCTYPE foo [<!ENTITY xxe SYSTEM "file:///C:/Windows/win.ini">]>
            <Invoice xmlns="urn:oasis:names:specification:ubl:schema:xsd:Invoice-2">
              <ID>&xxe;</ID>
            </Invoice>
            """;

        InvoiceValidationResult result = InvoiceValidator.Validate(xxe);

        Assert.False(result.IsValid);
        Assert.Null(result.Invoice);
        Assert.Contains(result.Errors, e => e.RuleId == "XML-SYNTAX");
    }

    [Fact]
    public void DecimalOverflowValue_DoesNotThrowOverflowException()
    {
        XDocument doc = XDocument.Load(GetBaseExamplePath());
        doc.Root!.Element(Cac + "LegalMonetaryTotal")!
            .Element(Cbc + "PayableAmount")!
            .Value = "99999999999999999999999999999999999999999";

        InvoiceValidationResult result = InvoiceValidator.Validate(doc.ToString());

        Assert.False(result.IsValid);
    }

    [Fact]
    public void NonSeekableStream_ValidatesCleanlyWithoutClosingStream()
    {
        byte[] bytes = File.ReadAllBytes(GetBaseExamplePath());
        using var inner = new MemoryStream(bytes);
        using var nonSeekable = new NonSeekableReadStream(inner);

        InvoiceValidationResult result = InvoiceValidator.Validate(nonSeekable, ValidationProfile.PeppolBis3);

        Assert.True(result.IsValid, string.Join(Environment.NewLine, result.Errors));
        Assert.False(nonSeekable.WasDisposed);
        Assert.Equal("Snippet1", result.Invoice?.Id);
    }

    [Fact]
    public void Utf8BomAndEuropeanAccentsAndInlineComments_ValidateCleanly()
    {
        XDocument doc = XDocument.Load(GetBaseExamplePath());
        XElement idElem = doc.Root!.Element(Cbc + "ID")!;
        idElem.RemoveNodes();
        idElem.Add(new XComment("inline comment"), "INV-Łódź-2026");

        doc.Root.Element(Cac + "AccountingSupplierParty")!
            .Element(Cac + "Party")!
            .Element(Cac + "PartyLegalEntity")!
            .Element(Cbc + "RegistrationName")!
            .Value = "Müller & Société Ångström GmbH";

        byte[] utf8WithBom = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(doc.ToString())).ToArray();
        using var stream = new MemoryStream(utf8WithBom);

        InvoiceValidationResult result = InvoiceValidator.Validate(stream, ValidationProfile.PeppolBis3);

        Assert.True(result.IsValid, string.Join(Environment.NewLine, result.Errors));
        Assert.Equal("INV-Łódź-2026", result.Invoice?.Id);
        Assert.Equal("Müller & Société Ångström GmbH", result.Invoice?.Supplier?.RegistrationName);
    }

    [Fact]
    public void GermanLocaleCurrentCulture_DoesNotBreakDecimalOrDateParsing()
    {
        CultureInfo original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            using FileStream stream = File.OpenRead(GetBaseExamplePath());

            InvoiceValidationResult result = InvoiceValidator.Validate(stream, ValidationProfile.PeppolBis3);

            Assert.True(result.IsValid, string.Join(Environment.NewLine, result.Errors));
            Assert.Equal(1656.25m, result.Invoice?.LegalMonetaryTotal?.PayableAmount?.Value);
            Assert.Equal(new DateOnly(2017, 11, 13), result.Invoice?.IssueDate);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Fact]
    public void ConcurrentValidationAcross16Threads_IsThreadSafe()
    {
        byte[] bytes = File.ReadAllBytes(GetBaseExamplePath());

        Parallel.For(0, 64, new ParallelOptions { MaxDegreeOfParallelism = 16 }, _ =>
        {
            using var stream = new MemoryStream(bytes, writable: false);
            InvoiceValidationResult result = InvoiceValidator.Validate(stream, ValidationProfile.PeppolBis3);
            Assert.True(result.IsValid);
            Assert.Equal(1656.25m, result.Invoice?.LegalMonetaryTotal?.PayableAmount?.Value);
        });
    }

    [Fact]
    public void LargeInvoice_1000Lines_ValidatesCleanly()
    {
        XDocument doc = XDocument.Load(GetBaseExamplePath());
        XElement root = doc.Root!;

        // Remove document-level AllowanceCharge so math is clean for 1000 x 10.00 lines
        root.Elements(Cac + "AllowanceCharge").Remove();
        root.Elements(Cac + "InvoiceLine").Remove();

        for (int i = 1; i <= 1000; i++)
        {
            root.Add(new XElement(Cac + "InvoiceLine",
                new XElement(Cbc + "ID", i.ToString(CultureInfo.InvariantCulture)),
                new XElement(Cbc + "InvoicedQuantity", new XAttribute("unitCode", "C62"), "1"),
                new XElement(Cbc + "LineExtensionAmount", new XAttribute("currencyID", "EUR"), "10.00"),
                new XElement(Cac + "Item",
                    new XElement(Cbc + "Name", $"Item {i}"),
                    new XElement(Cac + "ClassifiedTaxCategory",
                        new XElement(Cbc + "ID", "S"),
                        new XElement(Cbc + "Percent", "25"),
                        new XElement(Cac + "TaxScheme", new XElement(Cbc + "ID", "VAT")))),
                new XElement(Cac + "Price",
                    new XElement(Cbc + "PriceAmount", new XAttribute("currencyID", "EUR"), "10.00"))));
        }

        // Update TaxTotal (10000.00 taxable, 2500.00 VAT) and LegalMonetaryTotal
        XElement taxTotal = root.Element(Cac + "TaxTotal")!;
        taxTotal.Element(Cbc + "TaxAmount")!.Value = "2500.00";
        XElement subtotal = taxTotal.Element(Cac + "TaxSubtotal")!;
        subtotal.Element(Cbc + "TaxableAmount")!.Value = "10000.00";
        subtotal.Element(Cbc + "TaxAmount")!.Value = "2500.00";

        XElement totals = root.Element(Cac + "LegalMonetaryTotal")!;
        totals.Element(Cbc + "LineExtensionAmount")!.Value = "10000.00";
        totals.Element(Cbc + "TaxExclusiveAmount")!.Value = "10000.00";
        totals.Element(Cbc + "TaxInclusiveAmount")!.Value = "12500.00";
        totals.Element(Cbc + "ChargeTotalAmount")?.Remove();
        totals.Element(Cbc + "PayableAmount")!.Value = "12500.00";

        InvoiceValidationResult result = InvoiceValidator.Validate(doc.ToString(), ValidationProfile.PeppolBis3);

        Assert.True(result.IsValid, string.Join(Environment.NewLine, result.Errors));
        Assert.Equal(1000, result.Invoice?.Lines.Count);
    }

    private static string GetBaseExamplePath()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "En16931Sharp.sln")))
        {
            dir = dir.Parent;
        }

        return Path.Combine(dir!.FullName, "specs", "peppol-bis-invoice-3", "rules", "examples", "base-example.xml");
    }

    private sealed class NonSeekableReadStream(Stream inner) : Stream
    {
        public bool WasDisposed { get; private set; }
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }
        public override void Flush() => throw new NotSupportedException();
        public override int Read(byte[] buffer, int offset, int count) => inner.Read(buffer, offset, count);
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        protected override void Dispose(bool disposing)
        {
            WasDisposed = true;
            base.Dispose(disposing);
        }
    }
}
