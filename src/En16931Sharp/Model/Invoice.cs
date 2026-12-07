namespace En16931Sharp.Model;

public enum DocumentKind
{
  Invoice,
  CreditNote
}

public sealed record Invoice(
  DocumentKind Kind,
  string? CustomizationId,
  string? ProfileId,
  string? Id,
  DateOnly? IssueDate,
  DateOnly? DueDate,
  DateOnly? TaxPointDate,
  string? TypeCode,
  string? DocumentCurrencyCode,
  string? TaxCurrencyCode,
  string? AccountingCost,
  string? BuyerReference,
  string? OrderReferenceId,
  InvoicePeriod? InvoicePeriod,
  IReadOnlyList<PrecedingInvoiceReference> PrecedingInvoiceReferences,
  IReadOnlyList<AdditionalDocumentReference> AdditionalDocumentReferences,
  Party? Supplier,
  Party? Customer,
  PayeeParty? Payee,
  TaxRepresentativeParty? TaxRepresentative,
  Delivery? Delivery,
  IReadOnlyList<PaymentMeans> PaymentMeans,
  IReadOnlyList<AllowanceCharge> AllowanceCharges,
  IReadOnlyList<TaxTotal> TaxTotals,
  LegalMonetaryTotal? LegalMonetaryTotal,
  IReadOnlyList<InvoiceLine> Lines,
  int RootNoteCount = 0,
  IReadOnlyList<string>? RootNotes = null
);