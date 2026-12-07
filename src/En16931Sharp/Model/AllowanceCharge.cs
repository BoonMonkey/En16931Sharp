namespace En16931Sharp.Model;

public sealed record AllowanceCharge(
  bool IsCharge,
  MonetaryAmount? Amount,
  MonetaryAmount? BaseAmount,
  decimal? MultiplierFactorNumeric,
  string? ReasonCode,
  string? Reason,
  TaxCategory? TaxCategory,
  string? ChargeIndicatorRaw = null
);
