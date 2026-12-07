namespace En16931Sharp.Model;

public sealed record InvoicePeriod(
  DateOnly? StartDate,
  DateOnly? EndDate,
  string? DescriptionCode
);

public sealed record PrecedingInvoiceReference(
  string? Id,
  DateOnly? IssueDate
);

public sealed record AdditionalDocumentReference(
  string? Id,
  string? DocumentTypeCode,
  string? AttachmentMimeCode,
  string? IdSchemeId = null
);

public sealed record PayeeParty(
  string? PartyIdentificationId,
  string? PartyIdentificationSchemeId,
  string? Name,
  string? CompanyId,
  string? CompanyIdSchemeId
);

public sealed record TaxRepresentativeParty(
  string? Name,
  string? VatId,
  string? TaxSchemeId,
  PostalAddress? PostalAddress
);

public sealed record Delivery(
  DateOnly? ActualDeliveryDate,
  string? LocationId,
  string? LocationSchemeId,
  PostalAddress? Address
);

public sealed record PaymentMeans(
  string? Code,
  string? PaymentId,
  string? PayeeAccountId,
  string? MandateId,
  string? CardPrimaryAccountNumber
);