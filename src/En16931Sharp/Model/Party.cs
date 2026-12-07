namespace En16931Sharp.Model;

public sealed record Party(
  string? EndpointId,
  string? EndpointSchemeId,
  string? PartyIdentificationId,
  string? PartyIdentificationSchemeId,
  string? Name,
  PostalAddress? PostalAddress,
  string? VatId,
  string? TaxSchemeId,
  string? RegistrationName,
  string? CompanyId,
  string? CompanyIdSchemeId,
  string? ContactName,
  string? ContactTelephone,
  string? ContactEmail
);