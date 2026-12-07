namespace En16931Sharp.Model;

public sealed record TaxCategory(
  string? Id,
  decimal? Percent,
  string? TaxExemptionReasonCode,
  string? TaxExemptionReason,
  string? TaxSchemeId
);