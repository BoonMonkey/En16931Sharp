using System.Collections.Frozen;
using En16931Sharp.CodeLists;
using En16931Sharp.Model;

namespace En16931Sharp.Validation.Rules.En16931;

internal static class En16931CodeListRules
{
    private const string Standard = "EN-16931";

    public static void Validate(Invoice invoice, List<ValidationIssue> errors)
    {
        // BR-CL-01: Invoice / CreditNote type code
        if (invoice.TypeCode is not null)
        {
            FrozenSet<string> allowedTypes = invoice.Kind == DocumentKind.CreditNote
                ? Uncl1001CreditNoteTypes.Codes
                : Uncl1001InvoiceTypes.Codes;

            CheckCode(invoice.TypeCode, allowedTypes, "BR-CL-01", "cbc:InvoiceTypeCode", "The document type code MUST be coded by the invoice and credit note related code lists of UNTDID 1001.", errors);
        }

        // BR-CL-04 & BR-CL-05: Document & Tax currency codes
        CheckCode(invoice.DocumentCurrencyCode, Iso4217Currencies.Codes, "BR-CL-04", "cbc:DocumentCurrencyCode", "Invoice currency code MUST be coded using ISO code list 4217 alpha-3.", errors);
        CheckCode(invoice.TaxCurrencyCode, Iso4217Currencies.Codes, "BR-CL-05", "cbc:TaxCurrencyCode", "Tax currency code MUST be coded using ISO code list 4217 alpha-3.", errors);

        // BR-CL-06: InvoicePeriod DescriptionCode
        CheckCode(invoice.InvoicePeriod?.DescriptionCode, Uncl2005DateCodes.Codes, "BR-CL-06", "cac:InvoicePeriod/cbc:DescriptionCode", "Value added tax point date code MUST be coded using a restriction of UNTDID 2005.", errors);

        // BR-CL-10, BR-CL-11, BR-CL-14, BR-CL-25: Parties & Countries
        ValidateParty(invoice.Supplier, "cac:AccountingSupplierParty/cac:Party", errors);
        ValidateParty(invoice.Customer, "cac:AccountingCustomerParty/cac:Party", errors);

        if (invoice.Payee is { } payee)
        {
            CheckCode(payee.PartyIdentificationSchemeId, IcdSchemes.Codes, "BR-CL-10", "cac:PayeeParty/cac:PartyIdentification/cbc:ID/@schemeID", "Any identifier identification scheme identifier MUST be coded using one of the ISO 6523 ICD list.", errors);
            CheckCode(payee.CompanyIdSchemeId, IcdSchemes.Codes, "BR-CL-11", "cac:PayeeParty/cac:PartyLegalEntity/cbc:CompanyID/@schemeID", "Any registration identifier identification scheme identifier MUST be coded using one of the ISO 6523 ICD list.", errors);
        }

        if (invoice.TaxRepresentative is { } taxRep)
        {
            CheckCode(taxRep.PostalAddress?.CountryCode, Iso3166Countries.Codes, "BR-CL-14", "cac:TaxRepresentativeParty/cac:PostalAddress/cac:Country/cbc:IdentificationCode", "Country codes in an invoice MUST be coded using ISO code list 3166-1.", errors);
        }

        // BR-CL-14 & BR-CL-26: Delivery
        if (invoice.Delivery is { } delivery)
        {
            CheckCode(delivery.LocationSchemeId, IcdSchemes.Codes, "BR-CL-26", "cac:Delivery/cac:DeliveryLocation/cbc:ID/@schemeID", "Delivery location identifier scheme identifier MUST belong to the ISO 6523 ICD code list.", errors);
            CheckCode(delivery.Address?.CountryCode, Iso3166Countries.Codes, "BR-CL-14", "cac:Delivery/cac:DeliveryLocation/cac:Address/cac:Country/cbc:IdentificationCode", "Country codes in an invoice MUST be coded using ISO code list 3166-1.", errors);
        }

        // BR-CL-16: PaymentMeansCode
        foreach (PaymentMeans pm in invoice.PaymentMeans)
        {
            CheckCode(pm.Code, Uncl4461PaymentMeans.Codes, "BR-CL-16", "cac:PaymentMeans/cbc:PaymentMeansCode", "Payment means in an invoice MUST be coded using UNCL4461 code list.", errors);
        }

        // BR-CL-24: Attachment MIME code
        foreach (AdditionalDocumentReference doc in invoice.AdditionalDocumentReferences)
        {
            CheckCode(doc.AttachmentMimeCode, MimeCodes.Codes, "BR-CL-24", "cac:AdditionalDocumentReference/cac:Attachment/cbc:EmbeddedDocumentBinaryObject/@mimeCode", "For Mime code in attribute use MIMEMediaType.", errors);
        }

        // Document-level Allowances & Charges (BR-CL-03, BR-CL-17, BR-CL-19, BR-CL-20, BR-CL-22)
        foreach (AllowanceCharge ac in invoice.AllowanceCharges)
        {
            ValidateAllowanceCharge(ac, "cac:AllowanceCharge", errors);
        }

        // TaxTotals (BR-CL-03, BR-CL-17, BR-CL-22)
        foreach (TaxTotal tt in invoice.TaxTotals)
        {
            CheckCurrency(tt.TaxAmount, "cac:TaxTotal/cbc:TaxAmount", errors);
            foreach (TaxSubtotal sub in tt.Subtotals)
            {
                CheckCurrency(sub.TaxableAmount, "cac:TaxTotal/cac:TaxSubtotal/cbc:TaxableAmount", errors);
                CheckCurrency(sub.TaxAmount, "cac:TaxTotal/cac:TaxSubtotal/cbc:TaxAmount", errors);
                ValidateTaxCategory(sub.TaxCategory, "BR-CL-17", "cac:TaxTotal/cac:TaxSubtotal/cac:TaxCategory", errors);
            }
        }

        // LegalMonetaryTotal currencies (BR-CL-03)
        if (invoice.LegalMonetaryTotal is { } totals)
        {
            CheckCurrency(totals.LineExtensionAmount, "cac:LegalMonetaryTotal/cbc:LineExtensionAmount", errors);
            CheckCurrency(totals.TaxExclusiveAmount, "cac:LegalMonetaryTotal/cbc:TaxExclusiveAmount", errors);
            CheckCurrency(totals.TaxInclusiveAmount, "cac:LegalMonetaryTotal/cbc:TaxInclusiveAmount", errors);
            CheckCurrency(totals.AllowanceTotalAmount, "cac:LegalMonetaryTotal/cbc:AllowanceTotalAmount", errors);
            CheckCurrency(totals.ChargeTotalAmount, "cac:LegalMonetaryTotal/cbc:ChargeTotalAmount", errors);
            CheckCurrency(totals.PrepaidAmount, "cac:LegalMonetaryTotal/cbc:PrepaidAmount", errors);
            CheckCurrency(totals.PayableRoundingAmount, "cac:LegalMonetaryTotal/cbc:PayableRoundingAmount", errors);
            CheckCurrency(totals.PayableAmount, "cac:LegalMonetaryTotal/cbc:PayableAmount", errors);
        }

        // InvoiceLines (BR-CL-03, BR-CL-15, BR-CL-18, BR-CL-19, BR-CL-20, BR-CL-21, BR-CL-22, BR-CL-23)
        foreach (InvoiceLine line in invoice.Lines)
        {
            CheckCode(line.Quantity?.UnitCode, UneceRec20Units.Codes, "BR-CL-23", "cac:InvoiceLine/cbc:InvoicedQuantity/@unitCode", "Unit code MUST be coded according to the UN/ECE Recommendation 20 with Rec 21 extension.", errors);
            CheckCurrency(line.LineExtensionAmount, "cac:InvoiceLine/cbc:LineExtensionAmount", errors);

            foreach (AllowanceCharge ac in line.AllowanceCharges)
            {
                ValidateAllowanceCharge(ac, "cac:InvoiceLine/cac:AllowanceCharge", errors);
            }

            if (line.Item is { } item)
            {
                CheckCode(item.OriginCountryCode, Iso3166Countries.Codes, "BR-CL-15", "cac:InvoiceLine/cac:Item/cac:OriginCountry/cbc:IdentificationCode", "Country codes in an invoice MUST be coded using ISO code list 3166-1.", errors);
                CheckCode(item.StandardItemSchemeId, IcdSchemes.Codes, "BR-CL-21", "cac:InvoiceLine/cac:Item/cac:StandardItemIdentification/cbc:ID/@schemeID", "Item standard identifier scheme identifier MUST belong to the ISO 6523 ICD code list.", errors);
                ValidateTaxCategory(item.ClassifiedTaxCategory, "BR-CL-18", "cac:InvoiceLine/cac:Item/cac:ClassifiedTaxCategory", errors);
            }

            if (line.Price is { } price)
            {
                CheckCurrency(price.PriceAmount, "cac:InvoiceLine/cac:Price/cbc:PriceAmount", errors);
                CheckCode(price.BaseQuantity?.UnitCode, UneceRec20Units.Codes, "BR-CL-23", "cac:InvoiceLine/cac:Price/cbc:BaseQuantity/@unitCode", "Unit code MUST be coded according to the UN/ECE Recommendation 20 with Rec 21 extension.", errors);
                if (price.AllowanceCharge is { } priceAc)
                {
                    CheckCurrency(priceAc.Amount, "cac:InvoiceLine/cac:Price/cac:AllowanceCharge/cbc:Amount", errors);
                    CheckCurrency(priceAc.BaseAmount, "cac:InvoiceLine/cac:Price/cac:AllowanceCharge/cbc:BaseAmount", errors);
                }
            }
        }
    }

    private static void ValidateParty(Party? party, string basePath, List<ValidationIssue> errors)
    {
        if (party is null) return;

        if (party.EndpointSchemeId is { } eas && !EasSchemes.Codes.Contains(eas) && eas is not ("AN" or "AQ" or "AS" or "AU" or "EM"))
        {
            errors.Add(new ValidationIssue("BR-CL-25", ValidationSeverity.Error, $"{basePath}/cbc:EndpointID/@schemeID", "Endpoint identifier scheme identifier MUST belong to the CEF EAS code list.", Standard));
        }

        CheckCode(party.PartyIdentificationSchemeId, IcdSchemes.Codes, "BR-CL-10", $"{basePath}/cac:PartyIdentification/cbc:ID/@schemeID", "Any identifier identification scheme identifier MUST be coded using one of the ISO 6523 ICD list.", errors);
        CheckCode(party.CompanyIdSchemeId, IcdSchemes.Codes, "BR-CL-11", $"{basePath}/cac:PartyLegalEntity/cbc:CompanyID/@schemeID", "Any registration identifier identification scheme identifier MUST be coded using one of the ISO 6523 ICD list.", errors);
        CheckCode(party.PostalAddress?.CountryCode, Iso3166Countries.Codes, "BR-CL-14", $"{basePath}/cac:PostalAddress/cac:Country/cbc:IdentificationCode", "Country codes in an invoice MUST be coded using ISO code list 3166-1.", errors);
    }

    private static void ValidateAllowanceCharge(AllowanceCharge ac, string basePath, List<ValidationIssue> errors)
    {
        CheckCurrency(ac.Amount, $"{basePath}/cbc:Amount", errors);
        CheckCurrency(ac.BaseAmount, $"{basePath}/cbc:BaseAmount", errors);

        if (ac.IsCharge)
            CheckCode(ac.ReasonCode, Uncl7161ChargeReasons.Codes, "BR-CL-20", $"{basePath}/cbc:AllowanceChargeReasonCode", "Coded charge reasons MUST belong to the UNCL 7161 code list.", errors);
        else
            CheckCode(ac.ReasonCode, Uncl5189AllowanceReasons.Codes, "BR-CL-19", $"{basePath}/cbc:AllowanceChargeReasonCode", "Coded allowance reasons MUST belong to the UNCL 5189 code list.", errors);

        ValidateTaxCategory(ac.TaxCategory, "BR-CL-17", $"{basePath}/cac:TaxCategory", errors);
    }

    private static void ValidateTaxCategory(TaxCategory? cat, string ruleId, string basePath, List<ValidationIssue> errors)
    {
        if (cat is null) return;

        CheckCode(cat.Id, Uncl5305VatCategories.Codes, ruleId, $"{basePath}/cbc:ID", "Invoice tax categories MUST be coded using UNCL5305 code list.", errors);
        CheckCode(cat.TaxExemptionReasonCode, VatexCodes.Codes, "BR-CL-22", $"{basePath}/cbc:TaxExemptionReasonCode", "Tax exemption reason code MUST belong to the CEF VATEX code list.", errors);
    }

    private static void CheckCurrency(MonetaryAmount? amount, string path, List<ValidationIssue> errors)
    {
        if (amount is { } a)
            CheckCode(a.CurrencyId, Iso4217Currencies.Codes, "BR-CL-03", $"{path}/@currencyID", "currencyID MUST be coded using ISO code list 4217 alpha-3.", errors);
    }

    private static void CheckCode(
        string? code,
        FrozenSet<string> allowedCodes,
        string ruleId,
        string path,
        string message,
        List<ValidationIssue> errors)
    {
        if (code is not null && !allowedCodes.Contains(code))
        {
            errors.Add(new ValidationIssue(ruleId, ValidationSeverity.Error, path, message, Standard));
        }
    }
}