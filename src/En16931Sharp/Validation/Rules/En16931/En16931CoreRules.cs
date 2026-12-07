using En16931Sharp.Model;

namespace En16931Sharp.Validation.Rules.En16931;

internal static class En16931CoreRules
{
    private const string Standard = "EN-16931";

    public static void Validate(Invoice invoice, List<ValidationIssue> errors)
    {
        ValidateHeader(invoice, errors);
        ValidatePartiesAndDelivery(invoice, errors);
        ValidateTotalsAndTaxes(invoice, errors);
        ValidateAllowancesAndPayments(invoice, errors);
        ValidateLines(invoice, errors);
    }

    private static void ValidateHeader(Invoice invoice, List<ValidationIssue> errors)
    {
        if (string.IsNullOrWhiteSpace(invoice.CustomizationId))
            AddError(errors, "BR-01", "cbc:CustomizationID", "An Invoice shall have a Specification identifier (BT-24).");

        if (string.IsNullOrWhiteSpace(invoice.Id))
            AddError(errors, "BR-02", "cbc:ID", "An Invoice shall have an Invoice number (BT-1).");

        if (invoice.IssueDate is null)
            AddError(errors, "BR-03", "cbc:IssueDate", "An Invoice shall have an Invoice issue date (BT-2).");

        if (string.IsNullOrWhiteSpace(invoice.TypeCode))
            AddError(errors, "BR-04", "cbc:InvoiceTypeCode", "An Invoice shall have an Invoice type code (BT-3).");

        if (string.IsNullOrWhiteSpace(invoice.DocumentCurrencyCode))
            AddError(errors, "BR-05", "cbc:DocumentCurrencyCode", "An Invoice shall have an Invoice currency code (BT-5).");

        if (invoice.Lines.Count == 0)
            AddError(errors, "BR-16", "cac:InvoiceLine", "An Invoice shall have at least one Invoice line (BG-25).");

        if (invoice.InvoicePeriod is { StartDate: { } start, EndDate: { } end } && end < start)
            AddError(errors, "BR-29", "cac:InvoicePeriod", "Invoicing period end date (BT-74) shall be later or equal to start date (BT-73).");

        foreach (AdditionalDocumentReference doc in invoice.AdditionalDocumentReferences)
        {
            if (string.IsNullOrWhiteSpace(doc.Id))
                AddError(errors, "BR-52", "cac:AdditionalDocumentReference/cbc:ID", "Each Additional supporting document (BG-24) shall contain a reference (BT-122).");
        }

        if (invoice.TaxCurrencyCode is not null)
        {
            bool hasTaxCurrencyTotal = invoice.TaxTotals.Any(tt =>
                tt.TaxAmount is { } a && string.Equals(a.CurrencyId, invoice.TaxCurrencyCode, StringComparison.Ordinal));
            if (!hasTaxCurrencyTotal)
                AddError(errors, "BR-53", "cbc:TaxCurrencyCode", "If VAT accounting currency code (BT-6) is present, Invoice total VAT amount in accounting currency (BT-111) shall be provided.");
        }

        foreach (PrecedingInvoiceReference preceding in invoice.PrecedingInvoiceReferences)
        {
            if (string.IsNullOrWhiteSpace(preceding.Id))
                AddError(errors, "BR-55", "cac:BillingReference/cac:InvoiceDocumentReference/cbc:ID", "Each Preceding Invoice reference (BG-3) shall contain an identifier (BT-25).");
        }
    }

    private static void ValidatePartiesAndDelivery(Invoice invoice, List<ValidationIssue> errors)
    {
        if (string.IsNullOrWhiteSpace(invoice.Supplier?.RegistrationName))
            AddError(errors, "BR-06", "cac:AccountingSupplierParty/cac:Party/cac:PartyLegalEntity/cbc:RegistrationName", "An Invoice shall contain the Seller name (BT-27).");

        if (string.IsNullOrWhiteSpace(invoice.Customer?.RegistrationName))
            AddError(errors, "BR-07", "cac:AccountingCustomerParty/cac:Party/cac:PartyLegalEntity/cbc:RegistrationName", "An Invoice shall contain the Buyer name (BT-44).");

        if (invoice.Supplier?.PostalAddress is null)
            AddError(errors, "BR-08", "cac:AccountingSupplierParty/cac:Party/cac:PostalAddress", "An Invoice shall contain the Seller postal address (BG-5).");
        else if (string.IsNullOrWhiteSpace(invoice.Supplier.PostalAddress.CountryCode))
            AddError(errors, "BR-09", "cac:AccountingSupplierParty/cac:Party/cac:PostalAddress/cac:Country/cbc:IdentificationCode", "The Seller postal address (BG-5) shall contain a Seller country code (BT-40).");

        if (invoice.Customer?.PostalAddress is null)
            AddError(errors, "BR-10", "cac:AccountingCustomerParty/cac:Party/cac:PostalAddress", "An Invoice shall contain the Buyer postal address (BG-8).");
        else if (string.IsNullOrWhiteSpace(invoice.Customer.PostalAddress.CountryCode))
            AddError(errors, "BR-11", "cac:AccountingCustomerParty/cac:Party/cac:PostalAddress/cac:Country/cbc:IdentificationCode", "The Buyer postal address shall contain a Buyer country code (BT-55).");

        if (invoice.Supplier?.EndpointId is not null && string.IsNullOrWhiteSpace(invoice.Supplier.EndpointSchemeId))
            AddError(errors, "BR-62", "cac:AccountingSupplierParty/cac:Party/cbc:EndpointID", "The Seller electronic address (BT-34) shall have a Scheme identifier.");

        if (invoice.Customer?.EndpointId is not null && string.IsNullOrWhiteSpace(invoice.Customer.EndpointSchemeId))
            AddError(errors, "BR-63", "cac:AccountingCustomerParty/cac:Party/cbc:EndpointID", "The Buyer electronic address (BT-49) shall have a Scheme identifier.");

        if (invoice.Payee is { } payee)
        {
            bool sameName = payee.Name is not null && string.Equals(payee.Name, invoice.Supplier?.Name, StringComparison.Ordinal);
            bool sameId = payee.PartyIdentificationId is not null && string.Equals(payee.PartyIdentificationId, invoice.Supplier?.PartyIdentificationId, StringComparison.Ordinal);
            if (string.IsNullOrWhiteSpace(payee.Name) || sameName || sameId)
                AddError(errors, "BR-17", "cac:PayeeParty", "The Payee name (BT-59) shall be provided if the Payee (BG-10) is different from the Seller (BG-4).");
        }

        if (invoice.TaxRepresentative is { } taxRep)
        {
            if (string.IsNullOrWhiteSpace(taxRep.Name))
                AddError(errors, "BR-18", "cac:TaxRepresentativeParty/cac:PartyName/cbc:Name", "The Seller tax representative name (BT-62) shall be provided.");

            if (taxRep.PostalAddress is null)
                AddError(errors, "BR-19", "cac:TaxRepresentativeParty/cac:PostalAddress", "The Seller tax representative postal address (BG-12) shall be provided.");
            else if (string.IsNullOrWhiteSpace(taxRep.PostalAddress.CountryCode))
                AddError(errors, "BR-20", "cac:TaxRepresentativeParty/cac:PostalAddress/cac:Country/cbc:IdentificationCode", "The Seller tax representative postal address (BG-12) shall contain a country code (BT-69).");

            if (!IsVatScheme(taxRep.TaxSchemeId) || string.IsNullOrWhiteSpace(taxRep.VatId))
                AddError(errors, "BR-56", "cac:TaxRepresentativeParty/cac:PartyTaxScheme/cbc:CompanyID", "Each Seller tax representative party (BG-11) shall have a VAT identifier (BT-63).");
        }

        if (invoice.Delivery?.Address is { } deliveryAddr && string.IsNullOrWhiteSpace(deliveryAddr.CountryCode))
            AddError(errors, "BR-57", "cac:Delivery/cac:DeliveryLocation/cac:Address/cac:Country/cbc:IdentificationCode", "Each Deliver to address (BG-15) shall contain a country code (BT-80).");
    }

    private static void ValidateTotalsAndTaxes(Invoice invoice, List<ValidationIssue> errors)
    {
        if (invoice.LegalMonetaryTotal is { } totals)
        {
            if (totals.LineExtensionAmount is null)
                AddError(errors, "BR-12", "cac:LegalMonetaryTotal/cbc:LineExtensionAmount", "An Invoice shall have the Sum of Invoice line net amount (BT-106).");
            if (totals.TaxExclusiveAmount is null)
                AddError(errors, "BR-13", "cac:LegalMonetaryTotal/cbc:TaxExclusiveAmount", "An Invoice shall have the Invoice total amount without VAT (BT-109).");
            if (totals.TaxInclusiveAmount is null)
                AddError(errors, "BR-14", "cac:LegalMonetaryTotal/cbc:TaxInclusiveAmount", "An Invoice shall have the Invoice total amount with VAT (BT-112).");
            if (totals.PayableAmount is null)
                AddError(errors, "BR-15", "cac:LegalMonetaryTotal/cbc:PayableAmount", "An Invoice shall have the Amount due for payment (BT-115).");
        }

        foreach (TaxTotal tt in invoice.TaxTotals)
        {
            foreach (TaxSubtotal sub in tt.Subtotals)
            {
                if (sub.TaxableAmount is null)
                    AddError(errors, "BR-45", "cac:TaxTotal/cac:TaxSubtotal/cbc:TaxableAmount", "Each VAT breakdown (BG-23) shall have a VAT category taxable amount (BT-116).");
                if (sub.TaxAmount is null)
                    AddError(errors, "BR-46", "cac:TaxTotal/cac:TaxSubtotal/cbc:TaxAmount", "Each VAT breakdown (BG-23) shall have a VAT category tax amount (BT-117).");

                bool hasVatCat = sub.TaxCategory is { } cat && IsVatScheme(cat.TaxSchemeId) && !string.IsNullOrWhiteSpace(cat.Id);
                if (!hasVatCat)
                    AddError(errors, "BR-47", "cac:TaxTotal/cac:TaxSubtotal/cac:TaxCategory/cbc:ID", "Each VAT breakdown (BG-23) shall be defined through a VAT category code (BT-118).");

                if (hasVatCat && sub.TaxCategory!.Percent is null && !string.Equals(sub.TaxCategory.Id, "O", StringComparison.Ordinal))
                    AddError(errors, "BR-48", "cac:TaxTotal/cac:TaxSubtotal/cac:TaxCategory/cbc:Percent", "Each VAT breakdown (BG-23) shall have a VAT category rate (BT-119), except if not subject to VAT.");
            }
        }
    }

    private static void ValidateAllowancesAndPayments(Invoice invoice, List<ValidationIssue> errors)
    {
        foreach (AllowanceCharge ac in invoice.AllowanceCharges)
        {
            bool hasVatCat = ac.TaxCategory is { } cat && IsVatScheme(cat.TaxSchemeId) && !string.IsNullOrWhiteSpace(cat.Id);
            bool hasReason = !string.IsNullOrWhiteSpace(ac.Reason) || !string.IsNullOrWhiteSpace(ac.ReasonCode);

            if (ac.IsCharge)
            {
                if (ac.Amount is null) AddError(errors, "BR-36", "cac:AllowanceCharge/cbc:Amount", "Each Document level charge (BG-21) shall have an amount (BT-99).");
                if (!hasVatCat) AddError(errors, "BR-37", "cac:AllowanceCharge/cac:TaxCategory/cbc:ID", "Each Document level charge (BG-21) shall have a VAT category code (BT-102).");
                if (!hasReason) AddError(errors, "BR-38", "cac:AllowanceCharge", "Each Document level charge (BG-21) shall have a reason (BT-104) or reason code (BT-105).");
            }
            else
            {
                if (ac.Amount is null) AddError(errors, "BR-31", "cac:AllowanceCharge/cbc:Amount", "Each Document level allowance (BG-20) shall have an amount (BT-92).");
                if (!hasVatCat) AddError(errors, "BR-32", "cac:AllowanceCharge/cac:TaxCategory/cbc:ID", "Each Document level allowance (BG-20) shall have a VAT category code (BT-95).");
                if (!hasReason) AddError(errors, "BR-33", "cac:AllowanceCharge", "Each Document level allowance (BG-20) shall have a reason (BT-97) or reason code (BT-98).");
            }
        }

        foreach (PaymentMeans pm in invoice.PaymentMeans)
        {
            if (string.IsNullOrWhiteSpace(pm.Code))
                AddError(errors, "BR-49", "cac:PaymentMeans/cbc:PaymentMeansCode", "A Payment instruction (BG-16) shall specify the Payment means type code (BT-81).");

            if (pm.Code is "30" or "58" && string.IsNullOrWhiteSpace(pm.PayeeAccountId))
                AddError(errors, "BR-61", "cac:PaymentMeans/cac:PayeeFinancialAccount/cbc:ID", "If Payment means code is credit transfer (30 or 58), Payment account identifier (BT-84) shall be present.");

            if (pm.CardPrimaryAccountNumber is not null && pm.CardPrimaryAccountNumber.Length > 10)
                AddError(errors, "BR-51", "cac:PaymentMeans/cac:CardAccount/cbc:PrimaryAccountNumberID", "Card primary account number (BT-87) shall not exceed 10 digits.");
        }
    }

    private static void ValidateLines(Invoice invoice, List<ValidationIssue> errors)
    {
        foreach (InvoiceLine line in invoice.Lines)
        {
            if (string.IsNullOrWhiteSpace(line.Id))
                AddError(errors, "BR-21", "cac:InvoiceLine/cbc:ID", "Each Invoice line (BG-25) shall have an Invoice line identifier (BT-126).");
            if (line.Quantity is null)
                AddError(errors, "BR-22", "cac:InvoiceLine/cbc:InvoicedQuantity", "Each Invoice line (BG-25) shall have an Invoiced quantity (BT-129).");
            else if (string.IsNullOrWhiteSpace(line.Quantity.Value.UnitCode))
                AddError(errors, "BR-23", "cac:InvoiceLine/cbc:InvoicedQuantity/@unitCode", "An Invoice line (BG-25) shall have an Invoiced quantity unit code (BT-130).");
            if (line.LineExtensionAmount is null)
                AddError(errors, "BR-24", "cac:InvoiceLine/cbc:LineExtensionAmount", "Each Invoice line (BG-25) shall have an Invoice line net amount (BT-131).");
            if (string.IsNullOrWhiteSpace(line.Item?.Name))
                AddError(errors, "BR-25", "cac:InvoiceLine/cac:Item/cbc:Name", "Each Invoice line (BG-25) shall contain the Item name (BT-153).");

            if (line.Price?.PriceAmount is null)
                AddError(errors, "BR-26", "cac:InvoiceLine/cac:Price/cbc:PriceAmount", "Each Invoice line (BG-25) shall contain the Item net price (BT-146).");
            else if (line.Price.PriceAmount.Value.Value < 0m)
                AddError(errors, "BR-27", "cac:InvoiceLine/cac:Price/cbc:PriceAmount", "The Item net price (BT-146) shall NOT be negative.");

            if (line.Price?.AllowanceCharge?.BaseAmount is { } grossPrice && grossPrice.Value < 0m)
                AddError(errors, "BR-28", "cac:InvoiceLine/cac:Price/cac:AllowanceCharge/cbc:BaseAmount", "The Item gross price (BT-148) shall NOT be negative.");

            if (line.Period is { StartDate: { } start, EndDate: { } end } && end < start)
                AddError(errors, "BR-30", "cac:InvoiceLine/cac:InvoicePeriod", "Invoice line period end date (BT-135) shall be later or equal to start date (BT-134).");

            if (line.Item?.StandardItemId is not null && string.IsNullOrWhiteSpace(line.Item.StandardItemSchemeId))
                AddError(errors, "BR-64", "cac:InvoiceLine/cac:Item/cac:StandardItemIdentification/cbc:ID", "The Item standard identifier (BT-157) shall have a Scheme identifier.");

            if (line.Item?.CommodityClassifications is { } classifications)
            {
                foreach (CommodityClassification cc in classifications)
                {
                    if (string.IsNullOrWhiteSpace(cc.ListId))
                        AddError(errors, "BR-65", "cac:InvoiceLine/cac:Item/cac:CommodityClassification/cbc:ItemClassificationCode", "The Item classification identifier (BT-158) shall have a Scheme identifier.");
                }
            }

            if (line.Item?.AdditionalProperties is { } props)
            {
                foreach (ItemProperty prop in props)
                {
                    if (string.IsNullOrWhiteSpace(prop.Name) || string.IsNullOrWhiteSpace(prop.Value))
                        AddError(errors, "BR-54", "cac:InvoiceLine/cac:Item/cac:AdditionalItemProperty", "Each Item attribute (BG-32) shall contain an Item attribute name (BT-160) and an Item attribute value (BT-161).");
                }
            }


            foreach (AllowanceCharge ac in line.AllowanceCharges)
            {
                bool hasReason = !string.IsNullOrWhiteSpace(ac.Reason) || !string.IsNullOrWhiteSpace(ac.ReasonCode);
                if (ac.IsCharge)
                {
                    if (ac.Amount is null) AddError(errors, "BR-43", "cac:InvoiceLine/cac:AllowanceCharge/cbc:Amount", "Each Invoice line charge (BG-28) shall have an amount (BT-141).");
                    if (!hasReason) AddError(errors, "BR-44", "cac:InvoiceLine/cac:AllowanceCharge", "Each Invoice line charge (BG-28) shall have a reason (BT-144) or reason code (BT-145).");
                }
                else
                {
                    if (ac.Amount is null) AddError(errors, "BR-41", "cac:InvoiceLine/cac:AllowanceCharge/cbc:Amount", "Each Invoice line allowance (BG-27) shall have an amount (BT-136).");
                    if (!hasReason) AddError(errors, "BR-42", "cac:InvoiceLine/cac:AllowanceCharge", "Each Invoice line allowance (BG-27) shall have a reason (BT-139) or reason code (BT-140).");
                }
            }
        }
    }

    private static bool IsVatScheme(string? taxSchemeId) =>
        string.Equals(taxSchemeId?.Trim(), "VAT", StringComparison.OrdinalIgnoreCase);

    private static void AddError(List<ValidationIssue> errors, string ruleId, string path, string message) =>
        errors.Add(new ValidationIssue(ruleId, ValidationSeverity.Error, path, message, Standard));
}