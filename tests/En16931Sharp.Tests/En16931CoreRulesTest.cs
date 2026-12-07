using System.Xml.Linq;
using En16931Sharp.Validation;

namespace En16931Sharp.Tests;

public sealed class En16931CoreRulesTests
{
    private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";
    private static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";

    [Theory]
    [InlineData("BR-01", "CustomizationID")]
    [InlineData("BR-02", "ID")]
    [InlineData("BR-03", "IssueDate")]
    [InlineData("BR-04", "InvoiceTypeCode")]
    [InlineData("BR-05", "DocumentCurrencyCode")]
    public void MissingRootElement_FiresExpectedRule(string expectedRuleId, string elementName)
    {
        XDocument doc = LoadBaseExample();
        doc.Root!.Element(Cbc + elementName)!.Remove();

        InvoiceValidationResult result = ValidateDocument(doc);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.RuleId == expectedRuleId);
    }

    [Fact]
    public void MissingSupplierName_FiresBr06()
    {
        XDocument doc = LoadBaseExample();
        doc.Root!.Element(Cac + "AccountingSupplierParty")!
            .Element(Cac + "Party")!
            .Element(Cac + "PartyLegalEntity")!
            .Element(Cbc + "RegistrationName")!
            .Remove();

        InvoiceValidationResult result = ValidateDocument(doc);

        Assert.Contains(result.Errors, e => e.RuleId == "BR-06");
    }

    [Fact]
    public void MissingBuyerName_FiresBr07()
    {
        XDocument doc = LoadBaseExample();
        doc.Root!.Element(Cac + "AccountingCustomerParty")!
            .Element(Cac + "Party")!
            .Element(Cac + "PartyLegalEntity")!
            .Element(Cbc + "RegistrationName")!
            .Remove();

        InvoiceValidationResult result = ValidateDocument(doc);

        Assert.Contains(result.Errors, e => e.RuleId == "BR-07");
    }

    [Fact]
    public void MissingSupplierPostalAddress_FiresBr08Only()
    {
        XDocument doc = LoadBaseExample();
        doc.Root!.Element(Cac + "AccountingSupplierParty")!
            .Element(Cac + "Party")!
            .Element(Cac + "PostalAddress")!
            .Remove();

        InvoiceValidationResult result = ValidateDocument(doc);

        Assert.Contains(result.Errors, e => e.RuleId == "BR-08");
        Assert.DoesNotContain(result.Errors, e => e.RuleId == "BR-09");
    }

    [Fact]
    public void MissingSupplierCountryCode_FiresBr09()
    {
        XDocument doc = LoadBaseExample();
        doc.Root!.Element(Cac + "AccountingSupplierParty")!
            .Element(Cac + "Party")!
            .Element(Cac + "PostalAddress")!
            .Element(Cac + "Country")!
            .Element(Cbc + "IdentificationCode")!
            .Remove();

        InvoiceValidationResult result = ValidateDocument(doc);

        Assert.Contains(result.Errors, e => e.RuleId == "BR-09");
        Assert.DoesNotContain(result.Errors, e => e.RuleId == "BR-08");
    }

    [Fact]
    public void MissingBuyerPostalAddress_FiresBr10()
    {
        XDocument doc = LoadBaseExample();
        doc.Root!.Element(Cac + "AccountingCustomerParty")!
            .Element(Cac + "Party")!
            .Element(Cac + "PostalAddress")!
            .Remove();

        InvoiceValidationResult result = ValidateDocument(doc);

        Assert.Contains(result.Errors, e => e.RuleId == "BR-10");
    }

    [Fact]
    public void InvalidRootNoteSubjectCode_FiresBrCl08()
    {
        XDocument doc = LoadBaseExample();
        doc.Root!.Element(Cbc + "DocumentCurrencyCode")!.AddAfterSelf(new XElement(Cbc + "Note", "#BAD#Invalid note"));
        doc.Root!.Element(Cbc + "DocumentCurrencyCode")!.AddAfterSelf(new XElement(Cbc + "Note", "#BAD#Invalid note"));

        InvoiceValidationResult result = ValidateDocument(doc);

        Assert.Contains(result.Errors, e => e.RuleId == "BR-CL-08");
    }

    [Fact]
    public void InvalidObjectReferenceScheme_FiresBrCl07()
    {
        XDocument doc = LoadBaseExample();
        doc.Root!.Element(Cac + "AccountingSupplierParty")!.AddBeforeSelf(
            new XElement(Cac + "AdditionalDocumentReference",
                new XElement(Cbc + "ID", new XAttribute("schemeID", "INVALID"), "DOC1"),
                new XElement(Cbc + "DocumentTypeCode", "130")));

        InvoiceValidationResult result = ValidateDocument(doc);

        Assert.Contains(result.Errors, e => e.RuleId == "BR-CL-07");
    }

    [Fact]
    public void CommodityClassification_MissingAndInvalidListId_FiresBr65AndBrCl13()
    {
        XDocument doc1 = LoadBaseExample();
        XElement item1 = doc1.Root!.Element(Cac + "InvoiceLine")!.Element(Cac + "Item")!;
        item1.Element(Cac + "ClassifiedTaxCategory")!.AddBeforeSelf(
            new XElement(Cac + "CommodityClassification",
                new XElement(Cbc + "ItemClassificationCode", "12345")));

        Assert.Contains(ValidateDocument(doc1).Errors, e => e.RuleId == "BR-65");

        XDocument doc2 = LoadBaseExample();
        XElement item2 = doc2.Root!.Element(Cac + "InvoiceLine")!.Element(Cac + "Item")!;
        item2.Element(Cac + "ClassifiedTaxCategory")!.AddBeforeSelf(
            new XElement(Cac + "CommodityClassification",
                new XElement(Cbc + "ItemClassificationCode", new XAttribute("listID", "BAD"), "12345")));

        Assert.Contains(ValidateDocument(doc2).Errors, e => e.RuleId == "BR-CL-13");
    }

    [Fact]
    public void AdditionalItemProperty_MissingValue_FiresBr54()
    {
        XDocument doc = LoadBaseExample();
        XElement item = doc.Root!.Element(Cac + "InvoiceLine")!.Element(Cac + "Item")!;
        item.Add(new XElement(Cac + "AdditionalItemProperty",
            new XElement(Cbc + "Name", "Color")));

        InvoiceValidationResult result = ValidateDocument(doc);

        Assert.Contains(result.Errors, e => e.RuleId == "BR-54");
    }

    private static InvoiceValidationResult ValidateDocument(XDocument doc)
    {
        using var stream = new MemoryStream();
        doc.Save(stream);
        stream.Position = 0;
        return InvoiceValidator.Validate(stream);
    }

    private static XDocument LoadBaseExample()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "En16931Sharp.sln")))
        {
            dir = dir.Parent;
        }

        string path = Path.Combine(dir!.FullName, "specs", "peppol-bis-invoice-3", "rules", "examples", "base-example.xml");
        return XDocument.Load(path);
    }
}