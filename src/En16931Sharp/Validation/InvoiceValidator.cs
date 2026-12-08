using System.Xml;
using System.Xml.Schema;
using En16931Sharp.Parsing;
using En16931Sharp.Validation.Rules.En16931;
using En16931Sharp.Validation.Rules.Peppol;
using En16931Sharp.Validation.Xsd;

namespace En16931Sharp.Validation;

/// <summary>
/// Validates UBL 2.1 Invoice and CreditNote XML documents against OASIS XSD schemas,
/// EN 16931 business rules, and Peppol BIS Billing 3.0 rules.
/// </summary>
public static class InvoiceValidator
{
    /// <summary>
    /// Validates a UBL 2.1 XML document from a stream without closing the stream.
    /// </summary>
    public static InvoiceValidationResult Validate(
        Stream xmlStream,
        ValidationProfile profile = ValidationProfile.PeppolBis3,
        IEnumerable<IInvoiceRuleSet>? additionalRules = null
        )
    {
        ArgumentNullException.ThrowIfNull(xmlStream);
        return ValidateCore(xmlStream, textReader: null, profile, additionalRules);
    }

    /// <summary>
    /// Validates a UBL 2.1 XML document from an in-memory XML string.
    /// </summary>
    public static InvoiceValidationResult Validate(
        string xml,
        ValidationProfile profile = ValidationProfile.PeppolBis3,
        IEnumerable<IInvoiceRuleSet>? additionalRules = null)
    {
        ArgumentNullException.ThrowIfNull(xml);
        using var textReader = new StringReader(xml);
        return ValidateCore(xmlStream: null, textReader, profile, additionalRules);
    }

    private static InvoiceValidationResult ValidateCore(
        Stream? xmlStream,
        TextReader? textReader,
        ValidationProfile profile,
        IEnumerable<IInvoiceRuleSet>? additionalRules)
    {
        var errors = new List<ValidationIssue>();
        var warnings = new List<ValidationIssue>();

        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            ValidationType = ValidationType.Schema,
            Schemas = UblSchemaSet.Instance,
            ValidationFlags = XmlSchemaValidationFlags.ReportValidationWarnings
        };

        settings.ValidationEventHandler += (_, e) =>
        {
            var location = $"Line {e.Exception.LineNumber}, Pos {e.Exception.LinePosition}";
            var severity = e.Severity == XmlSeverityType.Warning
                ? ValidationSeverity.Warning
                : ValidationSeverity.Error;

            var issue = new ValidationIssue(
                RuleId: "UBL-XSD",
                Severity: severity,
                Path: location,
                Message: e.Message,
                Standard: "UBL-2.1");

            if (severity == ValidationSeverity.Warning)
                warnings.Add(issue);
            else
                errors.Add(issue);
        };

        ParsedDocument? parsed = null;

        try
        {
            using var reader = xmlStream is not null
                ? XmlReader.Create(xmlStream, settings)
                : XmlReader.Create(textReader!, settings);

            parsed = UblInvoiceParser.Parse(reader);
        }
        catch (XmlException ex)
        {
            errors.Add(new ValidationIssue(
                RuleId: "XML-SYNTAX",
                Severity: ValidationSeverity.Error,
                Path: $"Line {ex.LineNumber}, Pos {ex.LinePosition}",
                Message: ex.Message,
                Standard: "XML-1.0"));
        }

        if (parsed is not null)
        {
            En16931CoreRules.Validate(parsed.Invoice, errors);
            En16931DecimalRules.Validate(parsed.Invoice, errors);
            En16931CodeListRules.Validate(parsed.Invoice, errors);
            En16931CalculationRules.Validate(parsed.Invoice, errors);
            En16931VatCategoryRules.Validate(parsed.Invoice, errors);

            if (profile == ValidationProfile.PeppolBis3)
            {
                PeppolBis3Rules.Validate(parsed, errors);
            }

            if (additionalRules is not null)
            {
                foreach (IInvoiceRuleSet ruleSet in additionalRules)
                {
                    ruleSet.Validate(parsed.Invoice, errors, warnings);
                }
            }
        }
        else if (!errors.Any(e => e.RuleId == "XML-SYNTAX"))
        {
            errors.Add(new ValidationIssue(
                RuleId: "UBL-ROOT",
                Severity: ValidationSeverity.Error,
                Path: "/",
                Message: "Document root element must be a UBL 2.1 Invoice or CreditNote.",
                Standard: "UBL-2.1"));
        }

        return new InvoiceValidationResult(errors, warnings, parsed?.Invoice);
    }
}
