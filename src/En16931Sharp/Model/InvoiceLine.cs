namespace En16931Sharp.Model;

public sealed record ItemProperty(
  string? Name, 
  string? Value
);

public sealed record CommodityClassification(
  string? Code, 
  string? ListId
);

public sealed record InvoiceItem(
  string? Name,
  string? Description,
  string? SellersItemId,
  string? StandardItemId,
  string? StandardItemSchemeId,
  string? OriginCountryCode,
  IReadOnlyList<string> CommodityClassificationCodes,
  TaxCategory? ClassifiedTaxCategory,
  IReadOnlyList<CommodityClassification>? CommodityClassifications = null,
  IReadOnlyList<ItemProperty>? AdditionalProperties = null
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
  IReadOnlyList<string?>? DocumentReferenceTypeCodes = null,
  IReadOnlyList<AdditionalDocumentReference>? DocumentReferences = null
);