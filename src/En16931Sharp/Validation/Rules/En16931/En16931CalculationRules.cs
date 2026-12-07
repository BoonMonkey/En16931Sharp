using En16931Sharp.CodeLists;
using En16931Sharp.Model;

namespace En16931Sharp.Validation.Rules.En16931;

internal static class En16931CalculationRules
{
    private const string Standard = "EN-16931";

    public static void Validate(Invoice invoice, List<ValidationIssue> errors)
    {
        // BR-CO-03: TaxPointDate (BT-7) and InvoicePeriod/DescriptionCode (BT-8) are mutually exclusive
        if (invoice.TaxPointDate is not null && !string.IsNullOrWhiteSpace(invoice.InvoicePeriod?.DescriptionCode))
            AddError(errors, "BR-CO-03", "cbc:TaxPointDate", "Value added tax point date (BT-7) and Value added tax point date code (BT-8) are mutually exclusive.");

        // BR-CO-09: VAT ID prefixes (ISO 3166-1 alpha-2 + EL, XI, 1A)
        CheckVatPrefix(invoice.Supplier?.VatId, invoice.Supplier?.TaxSchemeId, "cac:AccountingSupplierParty/cac:Party/cac:PartyTaxScheme/cbc:CompanyID", errors);
        CheckVatPrefix(invoice.Customer?.VatId, invoice.Customer?.TaxSchemeId, "cac:AccountingCustomerParty/cac:Party/cac:PartyTaxScheme/cbc:CompanyID", errors);
        CheckVatPrefix(invoice.TaxRepresentative?.VatId, invoice.TaxRepresentative?.TaxSchemeId, "cac:TaxRepresentativeParty/cac:PartyTaxScheme/cbc:CompanyID", errors);

        // BR-CO-18: At least one VAT breakdown group (BG-23)
        bool hasAnySubtotal = invoice.TaxTotals.Any(tt => tt.Subtotals.Count > 0);
        if (!hasAnySubtotal)
            AddError(errors, "BR-CO-18", "cac:TaxTotal/cac:TaxSubtotal", "An Invoice shall at least have one VAT breakdown group (BG-23).");

        // BR-CO-19: Document InvoicePeriod must have StartDate, EndDate, or DescriptionCode
        if (invoice.InvoicePeriod is { } period && period.StartDate is null && period.EndDate is null && string.IsNullOrWhiteSpace(period.DescriptionCode))
            AddError(errors, "BR-CO-19", "cac:InvoicePeriod", "If Invoicing period (BG-14) is used, the start date (BT-73) or end date (BT-74) shall be filled.");

        // BR-CO-21 & BR-CO-22: Document-level allowance/charge reasons
        foreach (AllowanceCharge ac in invoice.AllowanceCharges)
        {
            if (string.IsNullOrWhiteSpace(ac.Reason) && string.IsNullOrWhiteSpace(ac.ReasonCode))
            {
                if (ac.IsCharge)
                    AddError(errors, "BR-CO-22", "cac:AllowanceCharge", "Each Document level charge (BG-21) shall contain a reason (BT-104) or reason code (BT-105).");
                else
                    AddError(errors, "BR-CO-21", "cac:AllowanceCharge", "Each Document level allowance (BG-20) shall contain a reason (BT-97) or reason code (BT-98).");
            }
        }

        // BR-CO-26: Seller must have at least one identifier (BT-29, BT-30, or BT-31)
        if (invoice.Supplier is { } seller)
        {
            bool hasVatId = IsVatScheme(seller.TaxSchemeId) && !string.IsNullOrWhiteSpace(seller.VatId);
            bool hasCompanyId = !string.IsNullOrWhiteSpace(seller.CompanyId);
            bool hasNonSepaPartyId = !string.IsNullOrWhiteSpace(seller.PartyIdentificationId) && !string.Equals(seller.PartyIdentificationSchemeId, "SEPA", StringComparison.Ordinal);

            if (!hasVatId && !hasCompanyId && !hasNonSepaPartyId)
                AddError(errors, "BR-CO-26", "cac:AccountingSupplierParty/cac:Party", "Seller identifier (BT-29), legal registration identifier (BT-30), and/or Seller VAT identifier (BT-31) shall be present.");
        }

        // Line rules: BR-CO-04, BR-CO-20, BR-CO-23, BR-CO-24
        decimal lineNetSum = 0m;
        foreach (InvoiceLine line in invoice.Lines)
        {
            if (line.LineExtensionAmount is { } lineExt)
                lineNetSum += lineExt.Value;

            TaxCategory? lineTax = line.Item?.ClassifiedTaxCategory;
            if (lineTax is null || !IsVatScheme(lineTax.TaxSchemeId) || string.IsNullOrWhiteSpace(lineTax.Id))
                AddError(errors, "BR-CO-04", "cac:InvoiceLine/cac:Item/cac:ClassifiedTaxCategory/cbc:ID", "Each Invoice line (BG-25) shall be categorized with an Invoiced item VAT category code (BT-151).");

            if (line.Period is { } linePeriod && linePeriod.StartDate is null && linePeriod.EndDate is null)
                AddError(errors, "BR-CO-20", "cac:InvoiceLine/cac:InvoicePeriod", "If Invoice line period (BG-26) is used, start date (BT-134) or end date (BT-135) shall be filled.");

            foreach (AllowanceCharge ac in line.AllowanceCharges)
            {
                if (string.IsNullOrWhiteSpace(ac.Reason) && string.IsNullOrWhiteSpace(ac.ReasonCode))
                {
                    if (ac.IsCharge)
                        AddError(errors, "BR-CO-24", "cac:InvoiceLine/cac:AllowanceCharge", "Each Invoice line charge (BG-28) shall contain a reason (BT-144) or reason code (BT-145).");
                    else
                        AddError(errors, "BR-CO-23", "cac:InvoiceLine/cac:AllowanceCharge", "Each Invoice line allowance (BG-27) shall contain a reason (BT-139) or reason code (BT-140).");
                }
            }
        }

        // TaxTotal & TaxSubtotal math: BR-CO-14, BR-CO-17
        foreach (TaxTotal tt in invoice.TaxTotals)
        {
            if (tt.Subtotals.Count > 0 && tt.TaxAmount is { } ttAmt)
            {
                decimal subtotalTaxSum = tt.Subtotals.Sum(s => s.TaxAmount?.Value ?? 0m);
                if (ttAmt.Value != Round2(subtotalTaxSum))
                    AddError(errors, "BR-CO-14", "cac:TaxTotal/cbc:TaxAmount", "Invoice total VAT amount (BT-110) must equal sum of VAT category tax amounts (BT-117).");
            }

            foreach (TaxSubtotal sub in tt.Subtotals)
            {
                if (sub.TaxAmount is not { } subTaxAmt || sub.TaxableAmount is not { } subTaxableAmt)
                    continue;

                TaxCategory? cat = sub.TaxCategory;
                decimal? percent = cat is not null && IsVatScheme(cat.TaxSchemeId) ? cat.Percent : null;

                if (percent is null || Round0(percent.Value) == 0m)
                {
                    if (Round0(subTaxAmt.Value) != 0m)
                        AddError(errors, "BR-CO-17", "cac:TaxTotal/cac:TaxSubtotal/cbc:TaxAmount", "VAT category tax amount (BT-117) must be 0 when VAT rate (BT-119) is 0 or absent.");
                }
                else
                {
                    decimal expected = Round2(Math.Abs(subTaxableAmt.Value) * (percent.Value / 100m));
                    decimal actual = Math.Abs(subTaxAmt.Value);
                    if (actual - 1m >= expected || actual + 1m <= expected)
                        AddError(errors, "BR-CO-17", "cac:TaxTotal/cac:TaxSubtotal/cbc:TaxAmount", "VAT category tax amount (BT-117) must equal taxable amount (BT-116) x (VAT rate / 100), rounded to two decimals.");
                }
            }
        }

        // LegalMonetaryTotal math: BR-CO-10, BR-CO-11, BR-CO-12, BR-CO-13, BR-CO-15, BR-CO-16
        if (invoice.LegalMonetaryTotal is { } totals)
        {
            // BR-CO-10
            if (totals.LineExtensionAmount is { } lineExtTotal && lineExtTotal.Value != Round2(lineNetSum))
                AddError(errors, "BR-CO-10", "cac:LegalMonetaryTotal/cbc:LineExtensionAmount", "Sum of Invoice line net amount (BT-106) must equal sum of line net amounts (BT-131).");

            // BR-CO-11
            bool hasDocAllowances = invoice.AllowanceCharges.Any(ac => !ac.IsCharge);
            decimal docAllowanceSum = Round2(invoice.AllowanceCharges.Where(ac => !ac.IsCharge).Sum(ac => ac.Amount?.Value ?? 0m));
            if (totals.AllowanceTotalAmount is { } allowTotal)
            {
                if (allowTotal.Value != docAllowanceSum)
                    AddError(errors, "BR-CO-11", "cac:LegalMonetaryTotal/cbc:AllowanceTotalAmount", "Sum of allowances on document level (BT-107) must equal sum of document allowance amounts (BT-92).");
            }
            else if (hasDocAllowances)
            {
                AddError(errors, "BR-CO-11", "cac:LegalMonetaryTotal/cbc:AllowanceTotalAmount", "Sum of allowances on document level (BT-107) must be provided when document allowances exist.");
            }

            // BR-CO-12
            bool hasDocCharges = invoice.AllowanceCharges.Any(ac => ac.IsCharge);
            decimal docChargeSum = Round2(invoice.AllowanceCharges.Where(ac => ac.IsCharge).Sum(ac => ac.Amount?.Value ?? 0m));
            if (totals.ChargeTotalAmount is { } chargeTotal)
            {
                if (chargeTotal.Value != docChargeSum)
                    AddError(errors, "BR-CO-12", "cac:LegalMonetaryTotal/cbc:ChargeTotalAmount", "Sum of charges on document level (BT-108) must equal sum of document charge amounts (BT-99).");
            }
            else if (hasDocCharges)
            {
                AddError(errors, "BR-CO-12", "cac:LegalMonetaryTotal/cbc:ChargeTotalAmount", "Sum of charges on document level (BT-108) must be provided when document charges exist.");
            }

            // BR-CO-13
            if (totals.LineExtensionAmount is { } lExt && totals.TaxExclusiveAmount is { } taxExcl)
            {
                decimal expectedTaxExcl = Round2(lExt.Value + (totals.ChargeTotalAmount?.Value ?? 0m) - (totals.AllowanceTotalAmount?.Value ?? 0m));
                if (taxExcl.Value != expectedTaxExcl)
                    AddError(errors, "BR-CO-13", "cac:LegalMonetaryTotal/cbc:TaxExclusiveAmount", "Invoice total amount without VAT (BT-109) must equal BT-106 - BT-107 + BT-108.");
            }

            // BR-CO-15
            if (invoice.DocumentCurrencyCode is not null && totals.TaxExclusiveAmount is { } taxExcl15 && totals.TaxInclusiveAmount is { } taxIncl15)
            {
                var docCurrencyTaxes = invoice.TaxTotals
                    .Where(tt => tt.TaxAmount is { } a && string.Equals(a.CurrencyId, invoice.DocumentCurrencyCode, StringComparison.Ordinal))
                    .Select(tt => tt.TaxAmount!.Value.Value)
                    .ToList();

                if (docCurrencyTaxes.Count != 1 || taxIncl15.Value != Round2(taxExcl15.Value + docCurrencyTaxes[0]))
                    AddError(errors, "BR-CO-15", "cac:LegalMonetaryTotal/cbc:TaxInclusiveAmount", "Invoice total amount with VAT (BT-112) must equal BT-109 + BT-110.");
            }

            // BR-CO-16
            if (totals.TaxInclusiveAmount is { } taxIncl16 && totals.PayableAmount is { } payable)
            {
                decimal lhs = Round2(payable.Value - (totals.PayableRoundingAmount?.Value ?? 0m));
                decimal rhs = Round2(taxIncl16.Value - (totals.PrepaidAmount?.Value ?? 0m));
                if (lhs != rhs)
                    AddError(errors, "BR-CO-16", "cac:LegalMonetaryTotal/cbc:PayableAmount", "Amount due for payment (BT-115) must equal BT-112 - BT-113 + BT-114.");
            }
        }
    }

    private static void CheckVatPrefix(string? vatId, string? taxSchemeId, string path, List<ValidationIssue> errors)
    {
        if (string.IsNullOrWhiteSpace(vatId) || !IsVatScheme(taxSchemeId))
            return;

        if (vatId.Length < 2)
        {
            AddError(errors, "BR-CO-09", path, "VAT identifier shall have a valid ISO 3166-1 alpha-2 country prefix (or EL/XI/1A).");
            return;
        }

        string prefix = vatId[..2];
        if (!Iso3166Countries.Codes.Contains(prefix) && prefix is not ("EL" or "XI" or "1A"))
            AddError(errors, "BR-CO-09", path, "VAT identifier shall have a valid ISO 3166-1 alpha-2 country prefix (or EL/XI/1A).");
    }

    private static bool IsVatScheme(string? taxSchemeId) =>
        string.Equals(taxSchemeId?.Trim(), "VAT", StringComparison.OrdinalIgnoreCase);

    private static decimal Round2(decimal value) =>
        Math.Round(value, 2, MidpointRounding.ToPositiveInfinity);

    private static decimal Round0(decimal value) =>
        Math.Round(value, 0, MidpointRounding.ToPositiveInfinity);

    private static void AddError(List<ValidationIssue> errors, string ruleId, string path, string message) =>
        errors.Add(new ValidationIssue(ruleId, ValidationSeverity.Error, path, message, Standard));
}