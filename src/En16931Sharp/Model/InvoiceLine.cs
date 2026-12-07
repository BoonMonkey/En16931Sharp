namespace En16931Sharp.Model;

public sealed record InvoiceItem(
  string? Name,
  string? Description,
  string? SellersItemId,
  string? StandardItemId,
  string? StandardItemSchemeId,
  string? OriginCountryCode,
  IReadOnlyList<string> CommodityClassificationCodes,
  TaxCategory? ClassifiedTaxCategory
);

public sealed record Price(
  MonetaryAmount? PriceAmount,
  Quantity? BaseQuantity,
  AllowanceCharge? AllowanceCharge
);

public sealed record InvoiceLine(
  string? Id,
  string? Note,
  Quantity? Quantity,
  MonetaryAmount? LineExtensionAmount,
  string? AccountingCost,
  string? OrderLineReferenceId,
  InvoicePeriod? Period,
  IReadOnlyList<AllowanceCharge> AllowanceCharges,
  InvoiceItem? Item,
  Price? Price,
  IReadOnlyList<string?>? DocumentReferenceTypeCodes = null
);