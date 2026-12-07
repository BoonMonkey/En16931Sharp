using En16931Sharp.Model;

namespace En16931Sharp.Validation.Rules.En16931;

internal static class En16931VatCategoryRules
{
    private const string Standard = "EN-16931";

    private enum RateRule { GreaterThanZero, GreaterOrEqualZero, MustBeZero, MustBeAbsent }
    private enum VatIdRule { SellerRequired, SellerAndBuyerRequired, AllProhibited }

    private readonly record struct VatCategorySpec(
        string Code,
        string Prefix,
        bool AllowMultipleBreakdowns,
        VatIdRule VatIdRequirement,
        RateRule RateRequirement,
        bool RequireExemptionReason);

    private static readonly VatCategorySpec[] Categories =
    [
        new("S",  "BR-S",  AllowMultipleBreakdowns: true,  VatIdRule.SellerRequired,         RateRule.GreaterThanZero,    RequireExemptionReason: false),
        new("Z",  "BR-Z",  AllowMultipleBreakdowns: false, VatIdRule.SellerRequired,         RateRule.MustBeZero,         RequireExemptionReason: false),
        new("E",  "BR-E",  AllowMultipleBreakdowns: false, VatIdRule.SellerRequired,         RateRule.MustBeZero,         RequireExemptionReason: true),
        new("AE", "BR-AE", AllowMultipleBreakdowns: false, VatIdRule.SellerAndBuyerRequired, RateRule.MustBeZero,         RequireExemptionReason: true),
        new("K",  "BR-IC", AllowMultipleBreakdowns: false, VatIdRule.SellerAndBuyerRequired, RateRule.MustBeZero,         RequireExemptionReason: true),
        new("G",  "BR-G",  AllowMultipleBreakdowns: false, VatIdRule.SellerRequired,         RateRule.MustBeZero,         RequireExemptionReason: true),
        new("O",  "BR-O",  AllowMultipleBreakdowns: false, VatIdRule.AllProhibited,          RateRule.MustBeAbsent,       RequireExemptionReason: true),
        new("L",  "BR-IG", AllowMultipleBreakdowns: true,  VatIdRule.SellerRequired,         RateRule.GreaterOrEqualZero, RequireExemptionReason: false),
        new("M",  "BR-IP", AllowMultipleBreakdowns: true,  VatIdRule.SellerRequired,         RateRule.GreaterOrEqualZero, RequireExemptionReason: false),
    ];

    public static void Validate(Invoice invoice, List<ValidationIssue> errors)
    {
        List<TaxSubtotal> allSubtotals = invoice.TaxTotals.SelectMany(tt => tt.Subtotals).ToList();

        bool hasSellerVatOrTaxId = !string.IsNullOrWhiteSpace(invoice.Supplier?.VatId)
            || !string.IsNullOrWhiteSpace(invoice.TaxRepresentative?.VatId);
        bool hasSellerVatOnly = (IsVatScheme(invoice.Supplier?.TaxSchemeId) && !string.IsNullOrWhiteSpace(invoice.Supplier?.VatId))
            || (IsVatScheme(invoice.TaxRepresentative?.TaxSchemeId) && !string.IsNullOrWhiteSpace(invoice.TaxRepresentative?.VatId));
        bool hasBuyerVatId = IsVatScheme(invoice.Customer?.TaxSchemeId) && !string.IsNullOrWhiteSpace(invoice.Customer?.VatId);
        bool hasBuyerLegalOrVat = hasBuyerVatId || !string.IsNullOrWhiteSpace(invoice.Customer?.CompanyId);

        foreach (VatCategorySpec spec in Categories)
        {
            ValidateCategory(invoice, allSubtotals, spec, hasSellerVatOrTaxId, hasSellerVatOnly, hasBuyerVatId, hasBuyerLegalOrVat, errors);
        }

        // Extra BR-O-11..14: "O" (Not subject to VAT) cannot be mixed with any other VAT category
        bool hasOBreakdown = allSubtotals.Any(s => IsCategory(s.TaxCategory, "O"));
        if (hasOBreakdown)
        {
            if (allSubtotals.Count > 1)
                AddError(errors, "BR-O-11", "cac:TaxTotal/cac:TaxSubtotal", "An Invoice with VAT category 'O' shall not contain other VAT breakdown groups.");
            if (invoice.Lines.Any(l => !IsCategory(l.Item?.ClassifiedTaxCategory, "O")))
                AddError(errors, "BR-O-12", "cac:InvoiceLine", "An Invoice with VAT category 'O' shall not contain lines with another VAT category.");
            if (invoice.AllowanceCharges.Any(ac => !ac.IsCharge && !IsCategory(ac.TaxCategory, "O")))
                AddError(errors, "BR-O-13", "cac:AllowanceCharge", "An Invoice with VAT category 'O' shall not contain allowances with another VAT category.");
            if (invoice.AllowanceCharges.Any(ac => ac.IsCharge && !IsCategory(ac.TaxCategory, "O")))
                AddError(errors, "BR-O-14", "cac:AllowanceCharge", "An Invoice with VAT category 'O' shall not contain charges with another VAT category.");
        }

        // Extra BR-IC-11 & BR-IC-12: Intra-community supply ("K") requires delivery date/period and delivery country
        if (allSubtotals.Any(s => IsCategory(s.TaxCategory, "K")))
        {
            bool hasDeliveryDateOrPeriod = invoice.Delivery?.ActualDeliveryDate is not null
                || invoice.InvoicePeriod?.StartDate is not null
                || invoice.InvoicePeriod?.EndDate is not null;
            if (!hasDeliveryDateOrPeriod)
                AddError(errors, "BR-IC-11", "cac:Delivery/cbc:ActualDeliveryDate", "Intra-community supply invoice shall have Actual delivery date (BT-72) or Invoicing period (BG-14).");

            if (string.IsNullOrWhiteSpace(invoice.Delivery?.Address?.CountryCode))
                AddError(errors, "BR-IC-12", "cac:Delivery/cac:DeliveryLocation/cac:Address/cac:Country/cbc:IdentificationCode", "Intra-community supply invoice shall have Deliver to country code (BT-80).");
        }
    }

    private static void ValidateCategory(
        Invoice invoice,
        List<TaxSubtotal> allSubtotals,
        VatCategorySpec spec,
        bool hasSellerVatOrTaxId,
        bool hasSellerVatOnly,
        bool hasBuyerVatId,
        bool hasBuyerLegalOrVat,
        List<ValidationIssue> errors)
    {
        List<InvoiceLine> catLines = invoice.Lines.Where(l => IsCategory(l.Item?.ClassifiedTaxCategory, spec.Code)).ToList();
        List<AllowanceCharge> catAllowances = invoice.AllowanceCharges.Where(ac => !ac.IsCharge && IsCategory(ac.TaxCategory, spec.Code)).ToList();
        List<AllowanceCharge> catCharges = invoice.AllowanceCharges.Where(ac => ac.IsCharge && IsCategory(ac.TaxCategory, spec.Code)).ToList();
        List<TaxSubtotal> catBreakdowns = allSubtotals.Where(s => IsCategory(s.TaxCategory, spec.Code)).ToList();

        // -01: Breakdown existence / count
        if (catLines.Count > 0 || catAllowances.Count > 0 || catCharges.Count > 0)
        {
            bool breakdownCountValid = spec.AllowMultipleBreakdowns
                ? catBreakdowns.Count >= 1
                : catBreakdowns.Count == 1;

            if (!breakdownCountValid)
                AddError(errors, $"{spec.Prefix}-01", "cac:TaxTotal/cac:TaxSubtotal", $"Invoice with VAT category '{spec.Code}' must have the required VAT breakdown group(s).");
        }

        // -02, -03, -04: Seller/Buyer VAT ID rules
        bool vatIdsValid = spec.VatIdRequirement switch
        {
            VatIdRule.SellerRequired => hasSellerVatOrTaxId,
            VatIdRule.SellerAndBuyerRequired => spec.Code == "AE"
                ? hasSellerVatOrTaxId && hasBuyerLegalOrVat
                : hasSellerVatOnly && hasBuyerVatId,
            VatIdRule.AllProhibited => !hasSellerVatOnly && !hasBuyerVatId,
            _ => true
        };

        if (!vatIdsValid)
        {
            if (catLines.Count > 0) AddError(errors, $"{spec.Prefix}-02", "cac:AccountingSupplierParty", $"VAT identifier requirement failed for lines with VAT category '{spec.Code}'.");
            if (catAllowances.Count > 0) AddError(errors, $"{spec.Prefix}-03", "cac:AccountingSupplierParty", $"VAT identifier requirement failed for allowances with VAT category '{spec.Code}'.");
            if (catCharges.Count > 0) AddError(errors, $"{spec.Prefix}-04", "cac:AccountingSupplierParty", $"VAT identifier requirement failed for charges with VAT category '{spec.Code}'.");
        }

        // -05, -06, -07: Rate checks on lines, allowances, charges
        foreach (InvoiceLine line in catLines)
        {
            if (!IsRateValid(line.Item?.ClassifiedTaxCategory?.Percent, spec.RateRequirement))
                AddError(errors, $"{spec.Prefix}-05", "cac:InvoiceLine/cac:Item/cac:ClassifiedTaxCategory/cbc:Percent", $"Invalid VAT rate on line for category '{spec.Code}'.");
        }

        foreach (AllowanceCharge ac in catAllowances)
        {
            if (!IsRateValid(ac.TaxCategory?.Percent, spec.RateRequirement))
                AddError(errors, $"{spec.Prefix}-06", "cac:AllowanceCharge/cac:TaxCategory/cbc:Percent", $"Invalid VAT rate on allowance for category '{spec.Code}'.");
        }

        foreach (AllowanceCharge ac in catCharges)
        {
            if (!IsRateValid(ac.TaxCategory?.Percent, spec.RateRequirement))
                AddError(errors, $"{spec.Prefix}-07", "cac:AllowanceCharge/cac:TaxCategory/cbc:Percent", $"Invalid VAT rate on charge for category '{spec.Code}'.");
        }

        // -08, -09, -10: Breakdown math & exemption reason checks
        foreach (TaxSubtotal sub in catBreakdowns)
        {
            decimal? rate = sub.TaxCategory?.Percent;

            // -08: Taxable amount = sum(lines) + sum(charges) - sum(allowances) matching category (and rate for multi-rate categories)
            if (sub.TaxableAmount is { } taxableAmt)
            {
                decimal lineSum = catLines
                    .Where(l => !spec.AllowMultipleBreakdowns || l.Item?.ClassifiedTaxCategory?.Percent == rate)
                    .Sum(l => l.LineExtensionAmount?.Value ?? 0m);
                decimal chargeSum = catCharges
                    .Where(c => !spec.AllowMultipleBreakdowns || c.TaxCategory?.Percent == rate)
                    .Sum(c => c.Amount?.Value ?? 0m);
                decimal allowSum = catAllowances
                    .Where(a => !spec.AllowMultipleBreakdowns || a.TaxCategory?.Percent == rate)
                    .Sum(a => a.Amount?.Value ?? 0m);

                decimal expectedTaxable = lineSum + chargeSum - allowSum;
                bool matches = spec.AllowMultipleBreakdowns
                    ? Math.Abs(taxableAmt.Value - expectedTaxable) < 1m
                    : taxableAmt.Value == Round2(expectedTaxable);

                if (!matches)
                    AddError(errors, $"{spec.Prefix}-08", "cac:TaxTotal/cac:TaxSubtotal/cbc:TaxableAmount", $"VAT category '{spec.Code}' taxable amount (BT-116) does not match line/allowance/charge sum.");
            }

            // -09: Tax amount
            if (sub.TaxAmount is { } taxAmt)
            {
                if (spec.AllowMultipleBreakdowns && sub.TaxableAmount is { } tAmt && rate is not null)
                {
                    decimal expectedTax = Round2(Math.Abs(tAmt.Value) * (rate.Value / 100m));
                    if (Math.Abs(Math.Abs(taxAmt.Value) - expectedTax) >= 1m)
                        AddError(errors, $"{spec.Prefix}-09", "cac:TaxTotal/cac:TaxSubtotal/cbc:TaxAmount", $"VAT category '{spec.Code}' tax amount (BT-117) does not match taxable amount x rate.");
                }
                else if (!spec.AllowMultipleBreakdowns && taxAmt.Value != 0m)
                {
                    AddError(errors, $"{spec.Prefix}-09", "cac:TaxTotal/cac:TaxSubtotal/cbc:TaxAmount", $"VAT category '{spec.Code}' tax amount (BT-117) shall be 0.");
                }
            }

            // -10: Exemption reason required vs prohibited
            bool hasExemption = !string.IsNullOrWhiteSpace(sub.TaxCategory?.TaxExemptionReason)
                || !string.IsNullOrWhiteSpace(sub.TaxCategory?.TaxExemptionReasonCode);
            if (spec.RequireExemptionReason && !hasExemption)
                AddError(errors, $"{spec.Prefix}-10", "cac:TaxTotal/cac:TaxSubtotal/cac:TaxCategory", $"VAT breakdown for category '{spec.Code}' shall have a VAT exemption reason or reason code.");
            else if (!spec.RequireExemptionReason && hasExemption)
                AddError(errors, $"{spec.Prefix}-10", "cac:TaxTotal/cac:TaxSubtotal/cac:TaxCategory", $"VAT breakdown for category '{spec.Code}' shall NOT have a VAT exemption reason or reason code.");
        }
    }

    private static bool IsRateValid(decimal? percent, RateRule rule) => rule switch
    {
        RateRule.GreaterThanZero => percent is > 0m,
        RateRule.GreaterOrEqualZero => percent is >= 0m,
        RateRule.MustBeZero => percent is 0m,
        RateRule.MustBeAbsent => percent is null,
        _ => true
    };

    private static bool IsCategory(TaxCategory? cat, string code) =>
        cat is not null && IsVatScheme(cat.TaxSchemeId) && string.Equals(cat.Id, code, StringComparison.Ordinal);

    private static bool IsVatScheme(string? taxSchemeId) =>
        string.Equals(taxSchemeId?.Trim(), "VAT", StringComparison.OrdinalIgnoreCase);

    private static decimal Round2(decimal value) =>
        Math.Round(value, 2, MidpointRounding.ToPositiveInfinity);

    private static void AddError(List<ValidationIssue> errors, string ruleId, string path, string message) =>
        errors.Add(new ValidationIssue(ruleId, ValidationSeverity.Error, path, message, Standard));
}