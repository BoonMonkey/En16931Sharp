namespace En16931Sharp.Model;

public sealed record TaxSubtotal(
  MonetaryAmount? TaxableAmount,
  MonetaryAmount? TaxAmount,
  TaxCategory? TaxCategory
);

public sealed record TaxTotal(
  MonetaryAmount? TaxAmount,
  IReadOnlyList<TaxSubtotal> Subtotals
);