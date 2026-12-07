using System.Globalization;
using System.Xml;
using En16931Sharp.Model;

namespace En16931Sharp.Parsing;

internal sealed record ParsedDocument(
    Invoice Invoice,
    IReadOnlyList<string> EmptyElementPaths,
    IReadOnlyList<string> InvalidDatePaths
);

internal static partial class UblInvoiceParser
{
    private const string InvoiceNamespace = "urn:oasis:names:specification:ubl:schema:xsd:Invoice-2";
    private const string CreditNoteNamespace = "urn:oasis:names:specification:ubl:schema:xsd:CreditNote-2";
    private const string CbcNamespace = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";
    private const string CacNamespace = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";

    public static ParsedDocument? Parse(XmlReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);
        var invalidDates = new List<string>();
        int rootNoteCount = 0;

        if (reader.MoveToContent() != XmlNodeType.Element)
            return null;

        DocumentKind? kind = (reader.NamespaceURI, reader.LocalName) switch
        {
            (InvoiceNamespace, "Invoice") => DocumentKind.Invoice,
            (CreditNoteNamespace, "CreditNote") => DocumentKind.CreditNote,
            _ => null
        };

        if (kind is null)
        {
            reader.Skip();
            return null;
        }

        var emptyElements = new List<string>();

        string? customizationId = null, profileId = null, id = null, typeCode = null;
        string? documentCurrencyCode = null, taxCurrencyCode = null;
        string? accountingCost = null, buyerReference = null, orderReferenceId = null;
        DateOnly? issueDate = null, dueDate = null, taxPointDate = null;
        InvoicePeriod? invoicePeriod = null;
        var precedingInvoices = new List<PrecedingInvoiceReference>();
        var additionalDocs = new List<AdditionalDocumentReference>();
        Party? supplier = null, customer = null;
        PayeeParty? payee = null;
        TaxRepresentativeParty? taxRepresentative = null;
        Delivery? delivery = null;
        var paymentMeans = new List<PaymentMeans>();
        var allowanceCharges = new List<AllowanceCharge>();
        var taxTotals = new List<TaxTotal>();
        LegalMonetaryTotal? legalMonetaryTotal = null;
        var lines = new List<InvoiceLine>();
        var rootNotes = new List<string>();

        ReadChildren(reader, emptyElements, r =>
        {
            switch (r.NamespaceURI, r.LocalName)
            {
                case (CbcNamespace, "CustomizationID"): customizationId = ReadTrimmedString(r, emptyElements); break;
                case (CbcNamespace, "ProfileID"): profileId = ReadTrimmedString(r, emptyElements); break;
                case (CbcNamespace, "ID"): id = ReadTrimmedString(r, emptyElements); break;
                case (CbcNamespace, "IssueDate"): issueDate = ReadDate(r, emptyElements, invalidDates); break;
                case (CbcNamespace, "DueDate"): dueDate = ReadDate(r, emptyElements, invalidDates); break;
                case (CbcNamespace, "TaxPointDate"): taxPointDate = ReadDate(r, emptyElements, invalidDates); break;
                case (CbcNamespace, "InvoiceTypeCode"):
                case (CbcNamespace, "CreditNoteTypeCode"): typeCode = ReadTrimmedString(r, emptyElements); break;
                case (CbcNamespace, "DocumentCurrencyCode"): documentCurrencyCode = ReadTrimmedString(r, emptyElements); break;
                case (CbcNamespace, "TaxCurrencyCode"): taxCurrencyCode = ReadTrimmedString(r, emptyElements); break;
                case (CbcNamespace, "AccountingCost"): accountingCost = ReadTrimmedString(r, emptyElements); break;
                case (CbcNamespace, "BuyerReference"): buyerReference = ReadTrimmedString(r, emptyElements); break;
                case (CacNamespace, "OrderReference"): orderReferenceId = ReadSingleChildId(r, emptyElements); break;
                case (CacNamespace, "InvoicePeriod"): invoicePeriod = ReadInvoicePeriod(r, emptyElements, invalidDates); break;
                case (CacNamespace, "BillingReference"):
                    if (ReadBillingReference(r, emptyElements, invalidDates) is { } billingRef)
                        precedingInvoices.Add(billingRef);
                    break;
                case (CacNamespace, "AdditionalDocumentReference"): additionalDocs.Add(ReadAdditionalDocumentReference(r, emptyElements)); break;
                case (CacNamespace, "AccountingSupplierParty"): supplier = ReadAccountingParty(r, emptyElements); break;
                case (CacNamespace, "AccountingCustomerParty"): customer = ReadAccountingParty(r, emptyElements); break;
                case (CacNamespace, "PayeeParty"): payee = ReadPayeeParty(r, emptyElements); break;
                case (CacNamespace, "TaxRepresentativeParty"): taxRepresentative = ReadTaxRepresentativeParty(r, emptyElements); break;
                case (CacNamespace, "Delivery"): delivery = ReadDelivery(r, emptyElements, invalidDates); break;
                case (CacNamespace, "PaymentMeans"): paymentMeans.Add(ReadPaymentMeans(r, emptyElements)); break;
                case (CacNamespace, "AllowanceCharge"): allowanceCharges.Add(ReadAllowanceCharge(r, emptyElements)); break;
                case (CacNamespace, "TaxTotal"): taxTotals.Add(ReadTaxTotal(r, emptyElements)); break;
                case (CacNamespace, "LegalMonetaryTotal"): legalMonetaryTotal = ReadLegalMonetaryTotal(r, emptyElements); break;
                case (CacNamespace, "InvoiceLine"):
                case (CacNamespace, "CreditNoteLine"): lines.Add(ReadInvoiceLine(r, emptyElements, invalidDates)); break;
                case (CbcNamespace, "Note"): rootNoteCount++; rootNotes.Add(ReadTrimmedString(r, emptyElements)); break;
                case (CbcNamespace, "EmbeddedDocumentBinaryObject"):
                    additionalDocs.Add(new AdditionalDocumentReference(null, null, r.GetAttribute("mimeCode")));
                    ReadTrimmedString(r, emptyElements);
                    break;
                default: SkipAndCheckEmpty(r, emptyElements); break;
            }
        });

        var invoice = new Invoice(
            kind.Value, customizationId, profileId, id, issueDate, dueDate, taxPointDate,
            typeCode, documentCurrencyCode, taxCurrencyCode, accountingCost, buyerReference,
            orderReferenceId, invoicePeriod, precedingInvoices, additionalDocs,
            supplier, customer, payee, taxRepresentative, delivery,
            paymentMeans, allowanceCharges, taxTotals, legalMonetaryTotal, lines, rootNoteCount, rootNotes);

        return new ParsedDocument(invoice, emptyElements, invalidDates);
    }

    private static string? ReadSingleChildId(XmlReader reader, List<string> empty)
    {
        string? id = null;
        ReadChildren(reader, empty, r =>
        {
            if (r.NamespaceURI == CbcNamespace && r.LocalName == "ID")
                id = ReadTrimmedString(r, empty);
            else
                SkipAndCheckEmpty(r, empty);
        });
        return id;
    }

    private static void ReadChildren(XmlReader reader, List<string> empty, Action<XmlReader> onChildElement)
    {
        string elementName = reader.Name;
        if (reader.IsEmptyElement)
        {
            empty.Add(elementName);
            reader.Read();
            return;
        }

        int parentDepth = reader.Depth;
        bool hasChildOrText = false;
        reader.Read();

        while (reader.NodeType != XmlNodeType.None && reader.Depth > parentDepth)
        {
            if (reader.NodeType == XmlNodeType.Element)
            {
                hasChildOrText = true;
                onChildElement(reader);
            }
            else
            {
                if (reader.NodeType is XmlNodeType.Text or XmlNodeType.CDATA && !string.IsNullOrWhiteSpace(reader.Value))
                    hasChildOrText = true;
                reader.Read();
            }
        }

        if (!hasChildOrText)
            empty.Add(elementName);

        if (reader.NodeType == XmlNodeType.EndElement && reader.Depth == parentDepth)
            reader.Read();
    }

    private static void SkipAndCheckEmpty(XmlReader reader, List<string> empty) =>
        ReadChildren(reader, empty, r => SkipAndCheckEmpty(r, empty));

    private static string ReadTrimmedString(XmlReader reader, List<string> empty)
    {
        string elementName = reader.Name;
        if (reader.IsEmptyElement)
        {
            empty.Add(elementName);
            reader.Read();
            return string.Empty;
        }

        string value = reader.ReadElementContentAsString().Trim();
        if (value.Length == 0)
        {
            empty.Add(elementName);
            return string.Empty;
        }

        return value;
    }

    private static DateOnly? ReadDate(XmlReader reader, List<string> empty, List<string> invalidDates)
    {
        string elementName = reader.Name;
        string value = ReadTrimmedString(reader, empty);
        if (string.IsNullOrEmpty(value))
            return null;

        if (value.Length == 10 && DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly date))
            return date;

        invalidDates.Add(elementName);
        return null;
    }

    private static decimal? ReadDecimal(XmlReader reader, List<string> empty)
    {
        string value = ReadTrimmedString(reader, empty);
        return !string.IsNullOrEmpty(value) && decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal number)
            ? number
            : null;
    }

    private static MonetaryAmount? ReadMonetaryAmount(XmlReader reader, List<string> empty)
    {
        string? currencyId = reader.GetAttribute("currencyID");
        decimal? value = ReadDecimal(reader, empty);
        return value is not null ? new MonetaryAmount(value.Value, currencyId) : null;
    }

    private static Quantity? ReadQuantity(XmlReader reader, List<string> empty)
    {
        string? unitCode = reader.GetAttribute("unitCode");
        decimal? value = ReadDecimal(reader, empty);
        return value is not null ? new Quantity(value.Value, unitCode) : null;
    }
}
