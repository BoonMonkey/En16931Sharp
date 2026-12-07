using System.Xml;
using En16931Sharp.Model;

namespace En16931Sharp.Parsing;

internal static partial class UblInvoiceParser
{
    private static InvoicePeriod ReadInvoicePeriod(XmlReader reader, List<string> empty, List<string> invalidDates)
    {
        DateOnly? start = null, end = null;
        string? descCode = null;
        ReadChildren(reader, empty, r =>
        {
            switch (r.NamespaceURI, r.LocalName)
            {
                case (CbcNamespace, "StartDate"): start = ReadDate(r, empty, invalidDates); break;
                case (CbcNamespace, "EndDate"): end = ReadDate(r, empty, invalidDates); break;
                case (CbcNamespace, "DescriptionCode"): descCode = ReadTrimmedString(r, empty); break;
                default: SkipAndCheckEmpty(r, empty); break;
            }
        });
        return new InvoicePeriod(start, end, descCode);
    }

    private static PrecedingInvoiceReference? ReadBillingReference(XmlReader reader, List<string> empty, List<string> invalidDates)
    {
        PrecedingInvoiceReference? result = null;
        ReadChildren(reader, empty, r =>
        {
            if (r.NamespaceURI == CacNamespace && r.LocalName == "InvoiceDocumentReference")
            {
                string? id = null;
                DateOnly? issueDate = null;
                ReadChildren(r, empty, inner =>
                {
                    switch (inner.NamespaceURI, inner.LocalName)
                    {
                        case (CbcNamespace, "ID"): id = ReadTrimmedString(inner, empty); break;
                        case (CbcNamespace, "IssueDate"): issueDate = ReadDate(inner, empty, invalidDates); break;
                        default: SkipAndCheckEmpty(inner, empty); break;
                    }
                });
                result = new PrecedingInvoiceReference(id, issueDate);
            }
            else
            {
                SkipAndCheckEmpty(r, empty);
            }
        });
        return result;
    }

    private static AdditionalDocumentReference ReadAdditionalDocumentReference(XmlReader reader, List<string> empty)
    {
        string? id = null, idSchemeId = null, docTypeCode = null, mimeCode = null;
        ReadChildren(reader, empty, r =>
        {
            switch (r.NamespaceURI, r.LocalName)
            {
                case (CbcNamespace, "ID"):
                    idSchemeId = r.GetAttribute("schemeID");
                    id = ReadTrimmedString(r, empty);
                    break;
                case (CbcNamespace, "DocumentTypeCode"): docTypeCode = ReadTrimmedString(r, empty); break;
                case (CacNamespace, "Attachment"):
                    ReadChildren(r, empty, att =>
                    {
                        if (att.NamespaceURI == CbcNamespace && att.LocalName == "EmbeddedDocumentBinaryObject")
                        {
                            mimeCode = att.GetAttribute("mimeCode");
                            ReadTrimmedString(att, empty);
                        }
                        else
                        {
                            SkipAndCheckEmpty(att, empty);
                        }
                    });
                    break;
                default: SkipAndCheckEmpty(r, empty); break;
            }
        });
        return new AdditionalDocumentReference(id, docTypeCode, mimeCode, idSchemeId);
    }

    private static Delivery ReadDelivery(XmlReader reader, List<string> empty, List<string> invalidDates)
    {
        DateOnly? date = null;
        string? locationId = null, locationScheme = null;
        PostalAddress? address = null;
        ReadChildren(reader, empty, r =>
        {
            switch (r.NamespaceURI, r.LocalName)
            {
                case (CbcNamespace, "ActualDeliveryDate"): date = ReadDate(r, empty, invalidDates); break;
                case (CacNamespace, "DeliveryLocation"):
                    ReadChildren(r, empty, dl =>
                    {
                        switch (dl.NamespaceURI, dl.LocalName)
                        {
                            case (CbcNamespace, "ID"):
                                locationScheme = dl.GetAttribute("schemeID");
                                locationId = ReadTrimmedString(dl, empty);
                                break;
                            case (CacNamespace, "Address"): address = ReadPostalAddress(dl, empty); break;
                            default: SkipAndCheckEmpty(dl, empty); break;
                        }
                    });
                    break;
                default: SkipAndCheckEmpty(r, empty); break;
            }
        });
        return new Delivery(date, locationId, locationScheme, address);
    }

    private static PaymentMeans ReadPaymentMeans(XmlReader reader, List<string> empty)
    {
        string? code = null, paymentId = null, payeeAccountId = null, mandateId = null, cardPan = null;
        ReadChildren(reader, empty, r =>
        {
            switch (r.NamespaceURI, r.LocalName)
            {
                case (CbcNamespace, "PaymentMeansCode"): code = ReadTrimmedString(r, empty); break;
                case (CbcNamespace, "PaymentID"): paymentId = ReadTrimmedString(r, empty); break;
                case (CacNamespace, "PayeeFinancialAccount"): payeeAccountId = ReadSingleChildId(r, empty); break;
                case (CacNamespace, "PaymentMandate"): mandateId = ReadSingleChildId(r, empty); break;
                case (CacNamespace, "CardAccount"):
                    ReadChildren(r, empty, ca =>
                    {
                        if (ca.NamespaceURI == CbcNamespace && ca.LocalName == "PrimaryAccountNumberID")
                            cardPan = ReadTrimmedString(ca, empty);
                        else
                            SkipAndCheckEmpty(ca, empty);
                    });
                    break;
                default: SkipAndCheckEmpty(r, empty); break;
            }
        });
        return new PaymentMeans(code, paymentId, payeeAccountId, mandateId, cardPan);
    }
}