namespace En16931Sharp.Model;

public sealed record LegalMonetaryTotal(
  MonetaryAmount? LineExtensionAmount,
  MonetaryAmount? TaxExclusiveAmount,
  MonetaryAmount? TaxInclusiveAmount,
  MonetaryAmount? AllowanceTotalAmount,
  MonetaryAmount? ChargeTotalAmount,
  MonetaryAmount? PrepaidAmount,
  MonetaryAmount? PayableRoundingAmount,
  MonetaryAmount? PayableAmount
);