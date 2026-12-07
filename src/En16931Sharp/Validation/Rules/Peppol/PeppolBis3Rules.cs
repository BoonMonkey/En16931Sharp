using System.Collections.Frozen;
using En16931Sharp.CodeLists;
using En16931Sharp.Model;
using En16931Sharp.Parsing;

namespace En16931Sharp.Validation.Rules.Peppol;

internal static class PeppolBis3Rules
{
    private const string Standard = "PEPPOL-BIS-3.0";
    private const string RequiredCustomizationPrefix = "urn:cen.eu:en16931:2017#compliant#urn:fdc:peppol.eu:2017:poacc:billing:3.0";

    private static readonly FrozenSet<string> ApprovedProfiles = FrozenSet.ToFrozenSet(
        [
            "urn:fdc:peppol.eu:2017:poacc:billing:01:1.0",
            "urn:peppol:france:billing:regulated",
            "urn:peppol:france:billing:non-regulated",
            "urn:peppol:bis:billing_with_response"
        ],
        StringComparer.Ordinal);

    private static readonly FrozenSet<string> ApprovedInvoiceTypes = FrozenSet.ToFrozenSet(
        ["71", "80", "82", "84", "102", "218", "219", "326", "331", "380", "382", "383", "384", "386", "388", "389", "393", "395", "553", "575", "623", "780", "817", "870", "875", "876", "877"],
        StringComparer.Ordinal);

    private static readonly FrozenSet<string> ApprovedCreditNoteTypes = FrozenSet.ToFrozenSet(
        ["381", "396", "81", "83", "532"],
        StringComparer.Ordinal);

    public static void Validate(ParsedDocument parsed, List<ValidationIssue> errors)
    {
        Invoice invoice = parsed.Invoice;

        // PEPPOL-EN16931-R008: No empty elements anywhere in document
        foreach (string path in parsed.EmptyElementPaths)
        {
            AddError(errors, "PEPPOL-EN16931-R008", path, "Document MUST not contain empty elements.");
        }

        // PEPPOL-EN16931-F001: Dates must be valid YYYY-MM-DD
        foreach (string path in parsed.InvalidDatePaths)
        {
            AddError(errors, "PEPPOL-EN16931-F001", path, "A date MUST be formatted YYYY-MM-DD.");
        }

        // PEPPOL-EN16931-R002: Max 1 root note unless both parties are German
        bool bothDe = invoice.Supplier?.PostalAddress?.CountryCode == "DE" && invoice.Customer?.PostalAddress?.CountryCode == "DE";
        bool bothSk = invoice.Supplier?.PostalAddress?.CountryCode == "SK" && invoice.Customer?.PostalAddress?.CountryCode == "SK";
        if (invoice.RootNoteCount > 1 && !bothDe)
            AddError(errors, "PEPPOL-EN16931-R002", "cbc:Note", "No more than one note is allowed on document level, unless both buyer and seller are German.");

        // PEPPOL-EN16931-P0100, P0101, P0112: Document type codes
        if (invoice.TypeCode is not null)
        {
            if (invoice.ProfileId is not null && ApprovedProfiles.Contains(invoice.ProfileId))
            {
                if (invoice.Kind == DocumentKind.Invoice && !ApprovedInvoiceTypes.Contains(invoice.TypeCode))
                    AddError(errors, "PEPPOL-EN16931-P0100", "cbc:InvoiceTypeCode", "Invoice type code MUST be set according to the profile.");
                else if (invoice.Kind == DocumentKind.CreditNote && !ApprovedCreditNoteTypes.Contains(invoice.TypeCode))
                    AddError(errors, "PEPPOL-EN16931-P0101", "cbc:CreditNoteTypeCode", "Credit note type code MUST be set according to the profile.");
            }

            if (invoice.Kind == DocumentKind.Invoice)
            {
                if ((invoice.TypeCode is "326" or "389" && !bothDe) || (invoice.TypeCode == "384" && !bothDe && !bothSk))
                    AddError(errors, "PEPPOL-EN16931-P0112", "cbc:InvoiceTypeCode", "Invoice type code is restricted to DE/SK organizations.");
            }
        }

        // PEPPOL-EN16931-CL001, CL006, R080
        foreach (AdditionalDocumentReference doc in invoice.AdditionalDocumentReferences)
        {
            if (doc.AttachmentMimeCode is { } mime && !MimeCodes.Codes.Contains(mime))
                AddError(errors, "PEPPOL-EN16931-CL001", "cac:AdditionalDocumentReference/cac:Attachment/cbc:EmbeddedDocumentBinaryObject/@mimeCode", "Mime code MUST be according to subset of IANA code list.");
        }

        if (invoice.Kind == DocumentKind.CreditNote && invoice.AdditionalDocumentReferences.Count(d => d.DocumentTypeCode == "50") > 1)
            AddError(errors, "PEPPOL-EN16931-R080", "cac:AdditionalDocumentReference", "Only one project reference is allowed on document level.");

        if (invoice.InvoicePeriod?.DescriptionCode is { } descCode && !Uncl2005DateCodes.Codes.Contains(descCode))
            AddError(errors, "PEPPOL-EN16931-CL006", "cac:InvoicePeriod/cbc:DescriptionCode", "Invoice period description code MUST be according to UNCL 2005.");
        foreach (string path in parsed.EmptyElementPaths)
        {
            AddError(errors, "PEPPOL-EN16931-R008", path, "Document MUST not contain empty elements.");
        }

        // PEPPOL-EN16931-R001 & R007: Business process (ProfileID)
        if (invoice.ProfileId is null)
            AddError(errors, "PEPPOL-EN16931-R001", "cbc:ProfileID", "Business process MUST be provided.");
        else if (!ApprovedProfiles.Contains(invoice.ProfileId))
            AddError(errors, "PEPPOL-EN16931-R007", "cbc:ProfileID", "Business process MUST have an approved identifier.");

        // PEPPOL-EN16931-R003: Buyer reference or Order reference
        if (invoice.BuyerReference is null && invoice.OrderReferenceId is null)
            AddError(errors, "PEPPOL-EN16931-R003", "cbc:BuyerReference", "A buyer reference or purchase order reference MUST be provided.");

        // PEPPOL-EN16931-R004: CustomizationID prefix & format
        if (invoice.CustomizationId is not null &&
            (!invoice.CustomizationId.StartsWith(RequiredCustomizationPrefix, StringComparison.Ordinal) ||
             invoice.CustomizationId.Contains("::", StringComparison.Ordinal)))
        {
            AddError(errors, "PEPPOL-EN16931-R004", "cbc:CustomizationID", $"Specification identifier MUST begin with '{RequiredCustomizationPrefix}' and not contain '::'.");
        }

        // PEPPOL-EN16931-R005: TaxCurrencyCode != DocumentCurrencyCode
        if (invoice.TaxCurrencyCode is not null && string.Equals(invoice.TaxCurrencyCode, invoice.DocumentCurrencyCode, StringComparison.Ordinal))
            AddError(errors, "PEPPOL-EN16931-R005", "cbc:TaxCurrencyCode", "VAT accounting currency code MUST be different from invoice currency code when provided.");

        // PEPPOL-EN16931-R010, R020, CL008: Electronic addresses & strict Peppol EAS list
        if (invoice.Customer?.EndpointId is null)
            AddError(errors, "PEPPOL-EN16931-R010", "cac:AccountingCustomerParty/cac:Party/cbc:EndpointID", "Buyer electronic address MUST be provided.");
        if (invoice.Customer?.EndpointSchemeId is { } buyerEas && !EasSchemes.Codes.Contains(buyerEas))
            AddError(errors, "PEPPOL-EN16931-CL008", "cac:AccountingCustomerParty/cac:Party/cbc:EndpointID/@schemeID", "Electronic address identifier scheme must be from the Peppol EAS code list.");

        if (invoice.Supplier?.EndpointId is null)
            AddError(errors, "PEPPOL-EN16931-R020", "cac:AccountingSupplierParty/cac:Party/cbc:EndpointID", "Seller electronic address MUST be provided.");
        if (invoice.Supplier?.EndpointSchemeId is { } sellerEas && !EasSchemes.Codes.Contains(sellerEas))
            AddError(errors, "PEPPOL-EN16931-CL008", "cac:AccountingSupplierParty/cac:Party/cbc:EndpointID/@schemeID", "Electronic address identifier scheme must be from the Peppol EAS code list.");

        // PEPPOL-EN16931-R053, R054, R055: TaxTotal structure & sign rules
        int taxTotalsWithSubtotals = invoice.TaxTotals.Count(tt => tt.Subtotals.Count > 0);
        int taxTotalsWithoutSubtotals = invoice.TaxTotals.Count(tt => tt.Subtotals.Count == 0);

        if (taxTotalsWithSubtotals != 1)
            AddError(errors, "PEPPOL-EN16931-R053", "cac:TaxTotal", "Only one tax total with tax subtotals MUST be provided.");

        int expectedTaxTotalsWithoutSubtotals = invoice.TaxCurrencyCode is not null ? 1 : 0;
        if (taxTotalsWithoutSubtotals != expectedTaxTotalsWithoutSubtotals)
            AddError(errors, "PEPPOL-EN16931-R054", "cac:TaxTotal", "Only one tax total without tax subtotals MUST be provided when tax currency code is provided.");

        if (invoice.TaxCurrencyCode is not null)
        {
            decimal? docTax = invoice.TaxTotals.FirstOrDefault(tt => string.Equals(tt.TaxAmount?.CurrencyId, invoice.DocumentCurrencyCode, StringComparison.Ordinal))?.TaxAmount?.Value;
            decimal? accTax = invoice.TaxTotals.FirstOrDefault(tt => string.Equals(tt.TaxAmount?.CurrencyId, invoice.TaxCurrencyCode, StringComparison.Ordinal))?.TaxAmount?.Value;
            if (docTax is { } d && accTax is { } a && ((d < 0m && a > 0m) || (d > 0m && a < 0m)))
                AddError(errors, "PEPPOL-EN16931-R055", "cac:TaxTotal/cbc:TaxAmount", "Invoice total VAT amount and VAT amount in accounting currency MUST have the same operational sign.");
        }

        // PEPPOL-EN16931-R061: Direct debit (code 59) requires Mandate ID
        foreach (PaymentMeans pm in invoice.PaymentMeans)
        {
            if (pm.Code is "49" or "59" && pm.MandateId is null)
                AddError(errors, "PEPPOL-EN16931-R061", "cac:PaymentMeans/cac:PaymentMandate/cbc:ID", "Mandate reference MUST be provided for direct debit.");
        }

        // PEPPOL-EN16931-R040, R041, R042: Document-level allowance/charge math
        foreach (AllowanceCharge ac in invoice.AllowanceCharges)
        {
            ValidateAllowanceCharge(ac, "cac:AllowanceCharge", errors);
        }

        // PEPPOL-EN16931-R051: All currencyIDs must equal DocumentCurrencyCode (except BT-111 accounting tax)
        ValidateCurrencies(invoice, errors);

        // PEPPOL-EN16931-P0104..P0111: VATEX exemption reason code <-> TaxCategory matching
        foreach (TaxSubtotal sub in invoice.TaxTotals.SelectMany(tt => tt.Subtotals))
        {
            ValidateVatexCategoryMatch(sub.TaxCategory, errors);
        }

        // Line-level Peppol rules: R040..R046, R110, R111, R120, R121, R130
        ValidateLines(invoice, errors);
    }

    private static void ValidateAllowanceCharge(AllowanceCharge ac, string path, List<ValidationIssue> errors)
    {
        if (ac.ChargeIndicatorRaw is not ("true" or "false"))
            AddError(errors, "PEPPOL-EN16931-R043", $"{path}/cbc:ChargeIndicator", "Allowance/charge ChargeIndicator value MUST equal 'true' or 'false'.");

        if (ac.ChargeIndicatorRaw == "false" && ac.ReasonCode is { } allowCode && !Uncl5189AllowanceReasons.Codes.Contains(allowCode))
            AddError(errors, "PEPPOL-EN16931-CL002", $"{path}/cbc:AllowanceChargeReasonCode", "Reason code MUST be according to subset of UNCL 5189.");

        if (ac.ChargeIndicatorRaw == "true" && ac.ReasonCode is { } chargeCode && !Uncl7161ChargeReasons.Codes.Contains(chargeCode))
            AddError(errors, "PEPPOL-EN16931-CL003", $"{path}/cbc:AllowanceChargeReasonCode", "Reason code MUST be according to UNCL 7161.");

        if (ac.MultiplierFactorNumeric is not null && ac.BaseAmount is null)
            AddError(errors, "PEPPOL-EN16931-R041", path, "Allowance/charge base amount MUST be provided when percentage is provided.");

        if (ac.BaseAmount is not null && ac.MultiplierFactorNumeric is null)
            AddError(errors, "PEPPOL-EN16931-R042", path, "Allowance/charge percentage MUST be provided when base amount is provided.");

        if (ac.BaseAmount is { } baseAmt && ac.MultiplierFactorNumeric is { } pct)
        {
            decimal expected = (baseAmt.Value * pct) / 100m;
            decimal actual = ac.Amount?.Value ?? 0m;
            if (Math.Abs(actual - expected) > 0.02m)
                AddError(errors, "PEPPOL-EN16931-R040", $"{path}/cbc:Amount", "Allowance/charge amount must equal base amount * percentage / 100.");
        }
    }

    private static void ValidateLines(Invoice invoice, List<ValidationIssue> errors)
    {
        foreach (InvoiceLine line in invoice.Lines)
        {
            foreach (AllowanceCharge ac in line.AllowanceCharges)
            {
                ValidateAllowanceCharge(ac, "cac:InvoiceLine/cac:AllowanceCharge", errors);
            }

            if (line.DocumentReferenceTypeCodes is { Count: > 1 })
                AddError(errors, "PEPPOL-EN16931-R100", "cac:InvoiceLine/cac:DocumentReference", "Only one invoiced object is allowed per line.");

            if (line.DocumentReferenceTypeCodes is { Count: > 0 } && line.DocumentReferenceTypeCodes.Any(c => c != "130"))
                AddError(errors, "PEPPOL-EN16931-R101", "cac:InvoiceLine/cac:DocumentReference/cbc:DocumentTypeCode", "Element Document reference can only be used for Invoice line object (code 130).");

            // R110 & R111: Line period within document invoice period
            if (invoice.InvoicePeriod is { } docPeriod && line.Period is { } linePeriod)
            {
                if (linePeriod.StartDate is { } ls &&
                    ((docPeriod.StartDate is { } ds && ls < ds) || (docPeriod.EndDate is { } de && ls > de)))
                {
                    AddError(errors, "PEPPOL-EN16931-R110", "cac:InvoiceLine/cac:InvoicePeriod/cbc:StartDate", "Start date of line period MUST be within invoice period.");
                }

                if (linePeriod.EndDate is { } le &&
                    ((docPeriod.StartDate is { } ds2 && le < ds2) || (docPeriod.EndDate is { } de2 && le > de2)))
                {
                    AddError(errors, "PEPPOL-EN16931-R111", "cac:InvoiceLine/cac:InvoicePeriod/cbc:EndDate", "End date of line period MUST be within invoice period.");
                }
            }

            if (line.Price is { } price)
            {
                // R121: BaseQuantity must be > 0
                if (price.BaseQuantity is { } baseQty && baseQty.Value <= 0m)
                    AddError(errors, "PEPPOL-EN16931-R121", "cac:InvoiceLine/cac:Price/cbc:BaseQuantity", "Base quantity MUST be a positive number above zero.");

                // R130: BaseQuantity unitCode must match line quantity unitCode
                if (price.BaseQuantity?.UnitCode is { } bUnit && line.Quantity?.UnitCode is { } lUnit && !string.Equals(bUnit, lUnit, StringComparison.Ordinal))
                    AddError(errors, "PEPPOL-EN16931-R130", "cac:InvoiceLine/cac:Price/cbc:BaseQuantity/@unitCode", "Unit code of price base quantity MUST be same as invoiced quantity.");

                // R044 & R046: Price-level AllowanceCharge
                if (price.AllowanceCharge is { } priceAc)
                {
                    if (priceAc.ChargeIndicatorRaw != "false")
                        AddError(errors, "PEPPOL-EN16931-R044", "cac:InvoiceLine/cac:Price/cac:AllowanceCharge/cbc:ChargeIndicator", "Charge on price level is NOT allowed. Only value 'false' allowed.");

                    if (priceAc.BaseAmount is { } gross && price.PriceAmount is { } net)
                    {
                        decimal allowance = priceAc.Amount?.Value ?? 0m;
                        if (net.Value != gross.Value - allowance)
                            AddError(errors, "PEPPOL-EN16931-R046", "cac:InvoiceLine/cac:Price/cbc:PriceAmount", "Item net price MUST equal (Gross price - Allowance amount) when gross price is provided.");
                    }
                }

                // R120: Line net amount calculation (0.02 slack)
                {
                    decimal lineExtVal = line.LineExtensionAmount?.Value ?? 0m;
                    decimal qtyVal = line.Quantity?.Value ?? 1m;
                    decimal priceVal = price.PriceAmount?.Value ?? 0m;
                    decimal baseQtyVal = price.BaseQuantity is { Value: > 0m } bq ? bq.Value : 1m;
                    decimal charges = line.AllowanceCharges.Where(a => a.IsCharge).Sum(a => a.Amount?.Value ?? 0m);
                    decimal allowances = line.AllowanceCharges.Where(a => !a.IsCharge).Sum(a => a.Amount?.Value ?? 0m);
                    decimal expected = (qtyVal * (priceVal / baseQtyVal)) + charges - allowances;

                    if (Math.Abs(lineExtVal - expected) > 0.02m)
                        AddError(errors, "PEPPOL-EN16931-R120", "cac:InvoiceLine/cbc:LineExtensionAmount", "Invoice line net amount MUST equal quantity * (price / base quantity) + line charges - line allowances.");
                }
            }
        }
    }

    private static void ValidateCurrencies(Invoice invoice, List<ValidationIssue> errors)
    {
        if (invoice.DocumentCurrencyCode is not { } docCurr) return;

        void Check(MonetaryAmount? amt, string path)
        {
            if (amt is { CurrencyId: { } c })
            {
                if (!Iso4217Currencies.Codes.Contains(c))
                    AddError(errors, "PEPPOL-EN16931-CL007", path, "Currency code must be according to ISO 4217.");
                if (!string.Equals(c, docCurr, StringComparison.Ordinal))
                    AddError(errors, "PEPPOL-EN16931-R051", path, "All currencyID attributes must match the invoice currency code (BT-5).");
            }
        }

        foreach (AllowanceCharge ac in invoice.AllowanceCharges)
        {
            Check(ac.Amount, "cac:AllowanceCharge/cbc:Amount");
            Check(ac.BaseAmount, "cac:AllowanceCharge/cbc:BaseAmount");
        }

        foreach (TaxTotal tt in invoice.TaxTotals)
        {
            // BT-111 (tax total without subtotals in TaxCurrencyCode) is the one allowed exception
            bool isAccountingTaxTotal = tt.Subtotals.Count == 0 && invoice.TaxCurrencyCode is not null && string.Equals(tt.TaxAmount?.CurrencyId, invoice.TaxCurrencyCode, StringComparison.Ordinal);
            if (!isAccountingTaxTotal)
                Check(tt.TaxAmount, "cac:TaxTotal/cbc:TaxAmount");

            foreach (TaxSubtotal sub in tt.Subtotals)
            {
                Check(sub.TaxableAmount, "cac:TaxTotal/cac:TaxSubtotal/cbc:TaxableAmount");
                Check(sub.TaxAmount, "cac:TaxTotal/cac:TaxSubtotal/cbc:TaxAmount");
            }
        }

        if (invoice.LegalMonetaryTotal is { } t)
        {
            Check(t.LineExtensionAmount, "cac:LegalMonetaryTotal/cbc:LineExtensionAmount");
            Check(t.TaxExclusiveAmount, "cac:LegalMonetaryTotal/cbc:TaxExclusiveAmount");
            Check(t.TaxInclusiveAmount, "cac:LegalMonetaryTotal/cbc:TaxInclusiveAmount");
            Check(t.AllowanceTotalAmount, "cac:LegalMonetaryTotal/cbc:AllowanceTotalAmount");
            Check(t.ChargeTotalAmount, "cac:LegalMonetaryTotal/cbc:ChargeTotalAmount");
            Check(t.PrepaidAmount, "cac:LegalMonetaryTotal/cbc:PrepaidAmount");
            Check(t.PayableRoundingAmount, "cac:LegalMonetaryTotal/cbc:PayableRoundingAmount");
            Check(t.PayableAmount, "cac:LegalMonetaryTotal/cbc:PayableAmount");
        }

        foreach (InvoiceLine line in invoice.Lines)
        {
            Check(line.LineExtensionAmount, "cac:InvoiceLine/cbc:LineExtensionAmount");
            foreach (AllowanceCharge ac in line.AllowanceCharges)
            {
                Check(ac.Amount, "cac:InvoiceLine/cac:AllowanceCharge/cbc:Amount");
                Check(ac.BaseAmount, "cac:InvoiceLine/cac:AllowanceCharge/cbc:BaseAmount");
            }
            if (line.Price is { } p)
            {
                Check(p.PriceAmount, "cac:InvoiceLine/cac:Price/cbc:PriceAmount");
                Check(p.AllowanceCharge?.Amount, "cac:InvoiceLine/cac:Price/cac:AllowanceCharge/cbc:Amount");
                Check(p.AllowanceCharge?.BaseAmount, "cac:InvoiceLine/cac:Price/cac:AllowanceCharge/cbc:BaseAmount");
            }
        }
    }

    private static void ValidateVatexCategoryMatch(TaxCategory? cat, List<ValidationIssue> errors)
    {
        if (cat?.TaxExemptionReasonCode is not { } vatex) return;

        (string RuleId, string ExpectedCategory)? requirement = vatex switch
        {
            "VATEX-EU-G"  => ("PEPPOL-EN16931-P0104", "G"),
            "VATEX-EU-O"  => ("PEPPOL-EN16931-P0105", "O"),
            "VATEX-EU-IC" => ("PEPPOL-EN16931-P0106", "K"),
            "VATEX-EU-AE" => ("PEPPOL-EN16931-P0107", "AE"),
            "VATEX-EU-D"  => ("PEPPOL-EN16931-P0108", "E"),
            "VATEX-EU-F"  => ("PEPPOL-EN16931-P0109", "E"),
            "VATEX-EU-I"  => ("PEPPOL-EN16931-P0110", "E"),
            "VATEX-EU-J"  => ("PEPPOL-EN16931-P0111", "E"),
            _ => null
        };

        if (requirement is { } req && !string.Equals(cat.Id, req.ExpectedCategory, StringComparison.Ordinal))
            AddError(errors, req.RuleId, "cac:TaxTotal/cac:TaxSubtotal/cac:TaxCategory/cbc:ID", $"Tax Category {req.ExpectedCategory} MUST be used when exemption reason code is {vatex}.");
    }

    private static void AddError(List<ValidationIssue> errors, string ruleId, string path, string message) =>
        errors.Add(new ValidationIssue(ruleId, ValidationSeverity.Error, path, message, Standard));
}