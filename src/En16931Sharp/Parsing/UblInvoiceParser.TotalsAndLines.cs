using System.Xml;
using En16931Sharp.Model;

namespace En16931Sharp.Parsing;

internal static partial class UblInvoiceParser
{
    private static TaxCategory ReadTaxCategory(XmlReader reader, List<string> empty)
    {
        string? id = null, exemptionCode = null, exemptionReason = null, taxSchemeId = null;
        decimal? percent = null;

        ReadChildren(reader, empty, r =>
        {
            switch (r.NamespaceURI, r.LocalName)
            {
                case (CbcNamespace, "ID"): id = ReadTrimmedString(r, empty); break;
                case (CbcNamespace, "Percent"): percent = ReadDecimal(r, empty); break;
                case (CbcNamespace, "TaxExemptionReasonCode"): exemptionCode = ReadTrimmedString(r, empty); break;
                case (CbcNamespace, "TaxExemptionReason"): exemptionReason = ReadTrimmedString(r, empty); break;
                case (CacNamespace, "TaxScheme"): taxSchemeId = ReadSingleChildId(r, empty); break;
                default: SkipAndCheckEmpty(r, empty); break;
            }
        });
        return new TaxCategory(id, percent, exemptionCode, exemptionReason, taxSchemeId);
    }

    private static AllowanceCharge ReadAllowanceCharge(XmlReader reader, List<string> empty)
    {
        bool isCharge = false;
        string? chargeIndicatorRaw = null;
        MonetaryAmount? amount = null, baseAmount = null;
        decimal? multiplier = null;
        string? reasonCode = null, reason = null;
        TaxCategory? taxCategory = null;

        ReadChildren(reader, empty, r =>
        {
            switch (r.NamespaceURI, r.LocalName)
            {
                case (CbcNamespace, "ChargeIndicator"):
                    string val = ReadTrimmedString(r, empty);
                    chargeIndicatorRaw = val;
                    isCharge = string.Equals(val, "true", StringComparison.OrdinalIgnoreCase) || val == "1";
                    break;
                case (CbcNamespace, "AllowanceChargeReasonCode"): reasonCode = ReadTrimmedString(r, empty); break;
                case (CbcNamespace, "AllowanceChargeReason"): reason = ReadTrimmedString(r, empty); break;
                case (CbcNamespace, "MultiplierFactorNumeric"): multiplier = ReadDecimal(r, empty); break;
                case (CbcNamespace, "Amount"): amount = ReadMonetaryAmount(r, empty); break;
                case (CbcNamespace, "BaseAmount"): baseAmount = ReadMonetaryAmount(r, empty); break;
                case (CacNamespace, "TaxCategory"): taxCategory = ReadTaxCategory(r, empty); break;
                default: SkipAndCheckEmpty(r, empty); break;
            }
        });

        return new AllowanceCharge(isCharge, amount, baseAmount, multiplier, reasonCode, reason, taxCategory, chargeIndicatorRaw);
    }

    private static TaxTotal ReadTaxTotal(XmlReader reader, List<string> empty)
    {
        MonetaryAmount? taxAmount = null;
        var subtotals = new List<TaxSubtotal>();

        ReadChildren(reader, empty, r =>
        {
            switch (r.NamespaceURI, r.LocalName)
            {
                case (CbcNamespace, "TaxAmount"): taxAmount = ReadMonetaryAmount(r, empty); break;
                case (CacNamespace, "TaxSubtotal"): subtotals.Add(ReadTaxSubtotal(r, empty)); break;
                default: SkipAndCheckEmpty(r, empty); break;
            }
        });

        return new TaxTotal(taxAmount, subtotals);
    }

    private static TaxSubtotal ReadTaxSubtotal(XmlReader reader, List<string> empty)
    {
        MonetaryAmount? taxableAmount = null, taxAmount = null;
        TaxCategory? taxCategory = null;

        ReadChildren(reader, empty, r =>
        {
            switch (r.NamespaceURI, r.LocalName)
            {
                case (CbcNamespace, "TaxableAmount"): taxableAmount = ReadMonetaryAmount(r, empty); break;
                case (CbcNamespace, "TaxAmount"): taxAmount = ReadMonetaryAmount(r, empty); break;
                case (CacNamespace, "TaxCategory"): taxCategory = ReadTaxCategory(r, empty); break;
                default: SkipAndCheckEmpty(r, empty); break;
            }
        });

        return new TaxSubtotal(taxableAmount, taxAmount, taxCategory);
    }

    private static LegalMonetaryTotal ReadLegalMonetaryTotal(XmlReader reader, List<string> empty)
    {
        MonetaryAmount? lineExt = null, taxExcl = null, taxIncl = null;
        MonetaryAmount? allowTotal = null, chargeTotal = null, prepaid = null, rounding = null, payable = null;

        ReadChildren(reader, empty, r =>
        {
            switch (r.NamespaceURI, r.LocalName)
            {
                case (CbcNamespace, "LineExtensionAmount"): lineExt = ReadMonetaryAmount(r, empty); break;
                case (CbcNamespace, "TaxExclusiveAmount"): taxExcl = ReadMonetaryAmount(r, empty); break;
                case (CbcNamespace, "TaxInclusiveAmount"): taxIncl = ReadMonetaryAmount(r, empty); break;
                case (CbcNamespace, "AllowanceTotalAmount"): allowTotal = ReadMonetaryAmount(r, empty); break;
                case (CbcNamespace, "ChargeTotalAmount"): chargeTotal = ReadMonetaryAmount(r, empty); break;
                case (CbcNamespace, "PrepaidAmount"): prepaid = ReadMonetaryAmount(r, empty); break;
                case (CbcNamespace, "PayableRoundingAmount"): rounding = ReadMonetaryAmount(r, empty); break;
                case (CbcNamespace, "PayableAmount"): payable = ReadMonetaryAmount(r, empty); break;
                default: SkipAndCheckEmpty(r, empty); break;
            }
        });

        return new LegalMonetaryTotal(lineExt, taxExcl, taxIncl, allowTotal, chargeTotal, prepaid, rounding, payable);
    }

    private static InvoiceLine ReadInvoiceLine(XmlReader reader, List<string> empty, List<string> invalidDates)
    {
        string? id = null, note = null, accountingCost = null, orderLineRefId = null;
        Quantity? qty = null;
        MonetaryAmount? lineExt = null;
        InvoicePeriod? period = null;
        var allowances = new List<AllowanceCharge>();
        var docRefTypeCodes = new List<string?>();
        var docRefs = new List<AdditionalDocumentReference>();
        InvoiceItem? item = null;
        Price? price = null;

        ReadChildren(reader, empty, r =>
        {
            switch (r.NamespaceURI, r.LocalName)
            {
                case (CbcNamespace, "ID"): id = ReadTrimmedString(r, empty); break;
                case (CbcNamespace, "Note"): note = ReadTrimmedString(r, empty); break;
                case (CbcNamespace, "InvoicedQuantity"):
                case (CbcNamespace, "CreditedQuantity"): qty = ReadQuantity(r, empty); break;
                case (CbcNamespace, "LineExtensionAmount"): lineExt = ReadMonetaryAmount(r, empty); break;
                case (CbcNamespace, "AccountingCost"): accountingCost = ReadTrimmedString(r, empty); break;
                case (CacNamespace, "OrderLineReference"):
                    ReadChildren(r, empty, olr =>
                    {
                        if (olr.NamespaceURI == CbcNamespace && olr.LocalName == "LineID")
                            orderLineRefId = ReadTrimmedString(olr, empty);
                        else
                            SkipAndCheckEmpty(olr, empty);
                    });
                    break;
                case (CacNamespace, "InvoicePeriod"): period = ReadInvoicePeriod(r, empty, invalidDates); break;
                case (CacNamespace, "AllowanceCharge"): allowances.Add(ReadAllowanceCharge(r, empty)); break;
                case (CacNamespace, "DocumentReference"):
                    string? docId = null, docIdScheme = null, docTypeCode = null;
                    ReadChildren(r, empty, dr =>
                    {
                        switch (dr.NamespaceURI, dr.LocalName)
                        {
                            case (CbcNamespace, "ID"):
                                docIdScheme = dr.GetAttribute("schemeID");
                                docId = ReadTrimmedString(dr, empty);
                                break;
                            case (CbcNamespace, "DocumentTypeCode"):
                                docTypeCode = ReadTrimmedString(dr, empty);
                                break;
                            default:
                                SkipAndCheckEmpty(dr, empty);
                                break;
                        }
                    });
                    docRefTypeCodes.Add(docTypeCode);
                    docRefs.Add(new AdditionalDocumentReference(docId, docTypeCode, AttachmentMimeCode: null, docIdScheme));
                    break;
                case (CacNamespace, "Item"): item = ReadInvoiceItem(r, empty); break;
                case (CacNamespace, "Price"): price = ReadPrice(r, empty); break;
                default: SkipAndCheckEmpty(r, empty); break;
            }
        });

        return new InvoiceLine(id, note, qty, lineExt, accountingCost, orderLineRefId, period, allowances, item, price, docRefTypeCodes, docRefs);
    }

    private static InvoiceItem ReadInvoiceItem(XmlReader reader, List<string> empty)
    {
        string? name = null, desc = null, sellersId = null, standardId = null, standardScheme = null, originCountry = null;
        var classificationCodes = new List<string>();
        var classifications = new List<CommodityClassification>();
        var properties = new List<ItemProperty>();
        TaxCategory? taxCategory = null;

        ReadChildren(reader, empty, r =>
        {
            switch (r.NamespaceURI, r.LocalName)
            {
                case (CbcNamespace, "Name"): name = ReadTrimmedString(r, empty); break;
                case (CbcNamespace, "Description"): desc = ReadTrimmedString(r, empty); break;
                case (CacNamespace, "SellersItemIdentification"): sellersId = ReadSingleChildId(r, empty); break;
                case (CacNamespace, "StandardItemIdentification"):
                    ReadChildren(r, empty, si =>
                    {
                        if (si.NamespaceURI == CbcNamespace && si.LocalName == "ID")
                        {
                            standardScheme = si.GetAttribute("schemeID");
                            standardId = ReadTrimmedString(si, empty);
                        }
                        else
                        {
                            SkipAndCheckEmpty(si, empty);
                        }
                    });
                    break;
                case (CacNamespace, "OriginCountry"):
                    ReadChildren(r, empty, oc =>
                    {
                        if (oc.NamespaceURI == CbcNamespace && oc.LocalName == "IdentificationCode")
                            originCountry = ReadTrimmedString(oc, empty);
                        else
                            SkipAndCheckEmpty(oc, empty);
                    });
                    break;
                case (CacNamespace, "CommodityClassification"):
                    ReadChildren(r, empty, cc =>
                    {
                        if (cc.NamespaceURI == CbcNamespace && cc.LocalName == "ItemClassificationCode")
                        {
                            string? listId = cc.GetAttribute("listID");
                            string code = ReadTrimmedString(cc, empty);
                            if (code.Length > 0)
                                classificationCodes.Add(code);
                            classifications.Add(new CommodityClassification(code.Length > 0 ? code : null, listId));
                        }
                        else
                        {
                            SkipAndCheckEmpty(cc, empty);
                        }
                    });
                    break;
                case (CacNamespace, "ClassifiedTaxCategory"): taxCategory = ReadTaxCategory(r, empty); break;
                case (CacNamespace, "AdditionalItemProperty"):
                    string? propName = null, propValue = null;
                    ReadChildren(r, empty, ip =>
                    {
                        switch (ip.NamespaceURI, ip.LocalName)
                        {
                            case (CbcNamespace, "Name"): propName = ReadTrimmedString(ip, empty); break;
                            case (CbcNamespace, "Value"): propValue = ReadTrimmedString(ip, empty); break;
                            default: SkipAndCheckEmpty(ip, empty); break;
                        }
                    });
                    properties.Add(new ItemProperty(propName, propValue));
                    break;
                default: SkipAndCheckEmpty(r, empty); break;
            }
        });

        return new InvoiceItem(name, desc, sellersId, standardId, standardScheme, originCountry, classificationCodes, taxCategory, classifications, properties);
    }

    private static Price ReadPrice(XmlReader reader, List<string> empty)
    {
        MonetaryAmount? priceAmount = null;
        Quantity? baseQty = null;
        AllowanceCharge? allowanceCharge = null;

        ReadChildren(reader, empty, r =>
        {
            switch (r.NamespaceURI, r.LocalName)
            {
                case (CbcNamespace, "PriceAmount"): priceAmount = ReadMonetaryAmount(r, empty); break;
                case (CbcNamespace, "BaseQuantity"): baseQty = ReadQuantity(r, empty); break;
                case (CacNamespace, "AllowanceCharge"): allowanceCharge = ReadAllowanceCharge(r, empty); break;
                default: SkipAndCheckEmpty(r, empty); break;
            }
        });

        return new Price(priceAmount, baseQty, allowanceCharge);
    }
}
