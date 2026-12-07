namespace En16931Sharp.Model;

public sealed record PostalAddress(
  string? StreetName,
  string? AdditionalStreetName,
  string? CityName,
  string? PostalZone,
  string? CountrySubentity,
  string? CountryCode
);