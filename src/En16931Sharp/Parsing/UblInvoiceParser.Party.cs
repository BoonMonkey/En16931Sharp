using System.Xml;
using En16931Sharp.Model;

namespace En16931Sharp.Parsing;

internal static partial class UblInvoiceParser
{
    private static Party? ReadAccountingParty(XmlReader reader, List<string> empty)
    {
        Party? party = null;
        ReadChildren(reader, empty, r =>
        {
            if (r.NamespaceURI == CacNamespace && r.LocalName == "Party")
                party = ReadParty(r, empty);
            else
                SkipAndCheckEmpty(r, empty);
        });
        return party;
    }

    private static Party ReadParty(XmlReader reader, List<string> empty)
    {
        string? endpointId = null, endpointScheme = null;
        string? partyId = null, partyIdScheme = null;
        string? name = null;
        PostalAddress? address = null;
        string? vatId = null, taxSchemeId = null;
        string? regName = null, companyId = null, companyIdScheme = null;
        string? contactName = null, contactTel = null, contactEmail = null;

        ReadChildren(reader, empty, r =>
        {
            switch (r.NamespaceURI, r.LocalName)
            {
                case (CbcNamespace, "EndpointID"):
                    endpointScheme = r.GetAttribute("schemeID");
                    endpointId = ReadTrimmedString(r, empty);
                    break;
                case (CacNamespace, "PartyIdentification"):
                    ReadChildren(r, empty, pi =>
                    {
                        if (pi.NamespaceURI == CbcNamespace && pi.LocalName == "ID")
                        {
                            partyIdScheme = pi.GetAttribute("schemeID");
                            partyId = ReadTrimmedString(pi, empty);
                        }
                        else
                        {
                            SkipAndCheckEmpty(pi, empty);
                        }
                    });
                    break;
                case (CacNamespace, "PartyName"):
                    ReadChildren(r, empty, pn =>
                    {
                        if (pn.NamespaceURI == CbcNamespace && pn.LocalName == "Name")
                            name = ReadTrimmedString(pn, empty);
                        else
                            SkipAndCheckEmpty(pn, empty);
                    });
                    break;
                case (CacNamespace, "PostalAddress"): address = ReadPostalAddress(r, empty); break;
                case (CacNamespace, "PartyTaxScheme"): (vatId, taxSchemeId) = ReadPartyTaxScheme(r, empty); break;
                case (CacNamespace, "PartyLegalEntity"):
                    ReadChildren(r, empty, ple =>
                    {
                        switch (ple.NamespaceURI, ple.LocalName)
                        {
                            case (CbcNamespace, "RegistrationName"): regName = ReadTrimmedString(ple, empty); break;
                            case (CbcNamespace, "CompanyID"):
                                companyIdScheme = ple.GetAttribute("schemeID");
                                companyId = ReadTrimmedString(ple, empty);
                                break;
                            default: SkipAndCheckEmpty(ple, empty); break;
                        }
                    });
                    break;
                case (CacNamespace, "Contact"):
                    ReadChildren(r, empty, c =>
                    {
                        switch (c.NamespaceURI, c.LocalName)
                        {
                            case (CbcNamespace, "Name"): contactName = ReadTrimmedString(c, empty); break;
                            case (CbcNamespace, "Telephone"): contactTel = ReadTrimmedString(c, empty); break;
                            case (CbcNamespace, "ElectronicMail"): contactEmail = ReadTrimmedString(c, empty); break;
                            default: SkipAndCheckEmpty(c, empty); break;
                        }
                    });
                    break;
                default: SkipAndCheckEmpty(r, empty); break;
            }
        });

        return new Party(
            endpointId, endpointScheme, partyId, partyIdScheme, name, address,
            vatId, taxSchemeId, regName, companyId, companyIdScheme,
            contactName, contactTel, contactEmail);
    }

    private static (string? CompanyId, string? TaxSchemeId) ReadPartyTaxScheme(XmlReader reader, List<string> empty)
    {
        string? companyId = null, taxSchemeId = null;
        ReadChildren(reader, empty, r =>
        {
            switch (r.NamespaceURI, r.LocalName)
            {
                case (CbcNamespace, "CompanyID"): companyId = ReadTrimmedString(r, empty); break;
                case (CacNamespace, "TaxScheme"): taxSchemeId = ReadSingleChildId(r, empty); break;
                default: SkipAndCheckEmpty(r, empty); break;
            }
        });
        return (companyId, taxSchemeId);
    }

    private static PostalAddress ReadPostalAddress(XmlReader reader, List<string> empty)
    {
        string? street = null, additionalStreet = null, city = null, postalZone = null, subentity = null, country = null;
        ReadChildren(reader, empty, r =>
        {
            switch (r.NamespaceURI, r.LocalName)
            {
                case (CbcNamespace, "StreetName"): street = ReadTrimmedString(r, empty); break;
                case (CbcNamespace, "AdditionalStreetName"): additionalStreet = ReadTrimmedString(r, empty); break;
                case (CbcNamespace, "CityName"): city = ReadTrimmedString(r, empty); break;
                case (CbcNamespace, "PostalZone"): postalZone = ReadTrimmedString(r, empty); break;
                case (CbcNamespace, "CountrySubentity"): subentity = ReadTrimmedString(r, empty); break;
                case (CacNamespace, "Country"):
                    ReadChildren(r, empty, c =>
                    {
                        if (c.NamespaceURI == CbcNamespace && c.LocalName == "IdentificationCode")
                            country = ReadTrimmedString(c, empty);
                        else
                            SkipAndCheckEmpty(c, empty);
                    });
                    break;
                default: SkipAndCheckEmpty(r, empty); break;
            }
        });
        return new PostalAddress(street, additionalStreet, city, postalZone, subentity, country);
    }

    private static PayeeParty ReadPayeeParty(XmlReader reader, List<string> empty)
    {
        string? partyId = null, partyIdScheme = null, name = null, companyId = null, companyIdScheme = null;
        ReadChildren(reader, empty, r =>
        {
            switch (r.NamespaceURI, r.LocalName)
            {
                case (CacNamespace, "PartyIdentification"):
                    ReadChildren(r, empty, pi =>
                    {
                        if (pi.NamespaceURI == CbcNamespace && pi.LocalName == "ID")
                        {
                            partyIdScheme = pi.GetAttribute("schemeID");
                            partyId = ReadTrimmedString(pi, empty);
                        }
                        else
                        {
                            SkipAndCheckEmpty(pi, empty);
                        }
                    });
                    break;
                case (CacNamespace, "PartyName"):
                    ReadChildren(r, empty, pn =>
                    {
                        if (pn.NamespaceURI == CbcNamespace && pn.LocalName == "Name")
                            name = ReadTrimmedString(pn, empty);
                        else
                            SkipAndCheckEmpty(pn, empty);
                    });
                    break;
                case (CacNamespace, "PartyLegalEntity"):
                    ReadChildren(r, empty, ple =>
                    {
                        if (ple.NamespaceURI == CbcNamespace && ple.LocalName == "CompanyID")
                        {
                            companyIdScheme = ple.GetAttribute("schemeID");
                            companyId = ReadTrimmedString(ple, empty);
                        }
                        else
                        {
                            SkipAndCheckEmpty(ple, empty);
                        }
                    });
                    break;
                default: SkipAndCheckEmpty(r, empty); break;
            }
        });
        return new PayeeParty(partyId, partyIdScheme, name, companyId, companyIdScheme);
    }

    private static TaxRepresentativeParty ReadTaxRepresentativeParty(XmlReader reader, List<string> empty)
    {
        string? name = null, vatId = null, taxSchemeId = null;
        PostalAddress? address = null;
        ReadChildren(reader, empty, r =>
        {
            switch (r.NamespaceURI, r.LocalName)
            {
                case (CacNamespace, "PartyName"):
                    ReadChildren(r, empty, pn =>
                    {
                        if (pn.NamespaceURI == CbcNamespace && pn.LocalName == "Name")
                            name = ReadTrimmedString(pn, empty);
                        else
                            SkipAndCheckEmpty(pn, empty);
                    });
                    break;
                case (CacNamespace, "PostalAddress"): address = ReadPostalAddress(r, empty); break;
                case (CacNamespace, "PartyTaxScheme"): (vatId, taxSchemeId) = ReadPartyTaxScheme(r, empty); break;
                default: SkipAndCheckEmpty(r, empty); break;
            }
        });
        return new TaxRepresentativeParty(name, vatId, taxSchemeId, address);
    }
}