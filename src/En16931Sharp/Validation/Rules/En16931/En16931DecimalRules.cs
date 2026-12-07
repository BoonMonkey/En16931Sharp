using En16931Sharp.Model;

namespace En16931Sharp.Validation.Rules.En16931;

internal static class En16931DecimalRules
{
    private const string Standard = "EN-16931";

    public static void Validate(Invoice invoice, List<ValidationIssue> errors)
    {
        foreach (AllowanceCharge ac in invoice.AllowanceCharges)
        {
            if (ac.IsCharge)
            {
                CheckMax2Decimals(ac.Amount, "BR-DEC-05", "cac:AllowanceCharge/cbc:Amount", "The allowed maximum number of decimals for the Document level charge amount (BT-99) is 2.", errors);
                CheckMax2Decimals(ac.BaseAmount, "BR-DEC-06", "cac:AllowanceCharge/cbc:BaseAmount", "The allowed maximum number of decimals for the Document level charge base amount (BT-100) is 2.", errors);
            }
            else
            {
                CheckMax2Decimals(ac.Amount, "BR-DEC-01", "cac:AllowanceCharge/cbc:Amount", "The allowed maximum number of decimals for the Document level allowance amount (BT-92) is 2.", errors);
                CheckMax2Decimals(ac.BaseAmount, "BR-DEC-02", "cac:AllowanceCharge/cbc:BaseAmount", "The allowed maximum number of decimals for the Document level allowance base amount (BT-93) is 2.", errors);
            }
        }

        if (invoice.LegalMonetaryTotal is { } totals)
        {
            CheckMax2Decimals(totals.LineExtensionAmount, "BR-DEC-09", "cac:LegalMonetaryTotal/cbc:LineExtensionAmount", "The allowed maximum number of decimals for the Sum of Invoice line net amount (BT-106) is 2.", errors);
            CheckMax2Decimals(totals.AllowanceTotalAmount, "BR-DEC-10", "cac:LegalMonetaryTotal/cbc:AllowanceTotalAmount", "The allowed maximum number of decimals for the Sum of allowances on document level (BT-107) is 2.", errors);
            CheckMax2Decimals(totals.ChargeTotalAmount, "BR-DEC-11", "cac:LegalMonetaryTotal/cbc:ChargeTotalAmount", "The allowed maximum number of decimals for the Sum of charges on document level (BT-108) is 2.", errors);
            CheckMax2Decimals(totals.TaxExclusiveAmount, "BR-DEC-12", "cac:LegalMonetaryTotal/cbc:TaxExclusiveAmount", "The allowed maximum number of decimals for the Invoice total amount without VAT (BT-109) is 2.", errors);
            CheckMax2Decimals(totals.TaxInclusiveAmount, "BR-DEC-14", "cac:LegalMonetaryTotal/cbc:TaxInclusiveAmount", "The allowed maximum number of decimals for the Invoice total amount with VAT (BT-112) is 2.", errors);
            CheckMax2Decimals(totals.PrepaidAmount, "BR-DEC-16", "cac:LegalMonetaryTotal/cbc:PrepaidAmount", "The allowed maximum number of decimals for the Paid amount (BT-113) is 2.", errors);
            CheckMax2Decimals(totals.PayableRoundingAmount, "BR-DEC-17", "cac:LegalMonetaryTotal/cbc:PayableRoundingAmount", "The allowed maximum number of decimals for the Rounding amount (BT-114) is 2.", errors);
            CheckMax2Decimals(totals.PayableAmount, "BR-DEC-18", "cac:LegalMonetaryTotal/cbc:PayableAmount", "The allowed maximum number of decimals for the Amount due for payment (BT-115) is 2.", errors);
        }

        foreach (TaxTotal taxTotal in invoice.TaxTotals)
        {
            if (taxTotal.TaxAmount is { } taxAmt)
            {
                if (string.Equals(taxAmt.CurrencyId, invoice.DocumentCurrencyCode, StringComparison.Ordinal))
                    CheckMax2Decimals(taxAmt, "BR-DEC-13", "cac:TaxTotal/cbc:TaxAmount", "The allowed maximum number of decimals for the Invoice total VAT amount (BT-110) is 2.", errors);

                if (invoice.TaxCurrencyCode is not null && string.Equals(taxAmt.CurrencyId, invoice.TaxCurrencyCode, StringComparison.Ordinal))
                    CheckMax2Decimals(taxAmt, "BR-DEC-15", "cac:TaxTotal/cbc:TaxAmount", "The allowed maximum number of decimals for the Invoice total VAT amount in accounting currency (BT-111) is 2.", errors);
            }

            foreach (TaxSubtotal sub in taxTotal.Subtotals)
            {
                CheckMax2Decimals(sub.TaxableAmount, "BR-DEC-19", "cac:TaxTotal/cac:TaxSubtotal/cbc:TaxableAmount", "The allowed maximum number of decimals for the VAT category taxable amount (BT-116) is 2.", errors);
                CheckMax2Decimals(sub.TaxAmount, "BR-DEC-20", "cac:TaxTotal/cac:TaxSubtotal/cbc:TaxAmount", "The allowed maximum number of decimals for the VAT category tax amount (BT-117) is 2.", errors);
            }
        }

        foreach (InvoiceLine line in invoice.Lines)
        {
            CheckMax2Decimals(line.LineExtensionAmount, "BR-DEC-23", "cac:InvoiceLine/cbc:LineExtensionAmount", "The allowed maximum number of decimals for the Invoice line net amount (BT-131) is 2.", errors);

            foreach (AllowanceCharge ac in line.AllowanceCharges)
            {
                if (ac.IsCharge)
                {
                    CheckMax2Decimals(ac.Amount, "BR-DEC-27", "cac:InvoiceLine/cac:AllowanceCharge/cbc:Amount", "The allowed maximum number of decimals for the Invoice line charge amount (BT-141) is 2.", errors);
                    CheckMax2Decimals(ac.BaseAmount, "BR-DEC-28", "cac:InvoiceLine/cac:AllowanceCharge/cbc:BaseAmount", "The allowed maximum number of decimals for the Invoice line charge base amount (BT-142) is 2.", errors);
                }
                else
                {
                    CheckMax2Decimals(ac.Amount, "BR-DEC-24", "cac:InvoiceLine/cac:AllowanceCharge/cbc:Amount", "The allowed maximum number of decimals for the Invoice line allowance amount (BT-136) is 2.", errors);
                    CheckMax2Decimals(ac.BaseAmount, "BR-DEC-25", "cac:InvoiceLine/cac:AllowanceCharge/cbc:BaseAmount", "The allowed maximum number of decimals for the Invoice line allowance base amount (BT-137) is 2.", errors);
                }
            }
        }
    }

    private static void CheckMax2Decimals(
        MonetaryAmount? amount,
        string ruleId,
        string path,
        string message,
        List<ValidationIssue> errors)
    {
        if (amount is { } a && a.Value.Scale > 2)
        {
            errors.Add(new ValidationIssue(ruleId, ValidationSeverity.Error, path, message, Standard));
        }
    }
}