using En16931Sharp.Model;
using En16931Sharp.Validation;

namespace En16931Sharp.Tests;

public sealed class ExtensibilityTests
{
    private sealed class WarningOnlyRuleSet : IInvoiceRuleSet
    {
        public void Validate(Invoice invoice, ICollection<ValidationIssue> errors, ICollection<ValidationIssue> warnings)
        {
            warnings.Add(new ValidationIssue("CUSTOM-WARN", ValidationSeverity.Warning, "cbc:ID", $"Checked invoice {invoice.Id}", "CUSTOM"));
        }
    }

    private sealed class RejectHighAmountRuleSet(decimal maxPayable) : IInvoiceRuleSet
    {
        public void Validate(Invoice invoice, ICollection<ValidationIssue> errors, ICollection<ValidationIssue> warnings)
        {
            if (invoice.LegalMonetaryTotal?.PayableAmount is { Value: var payable } && payable > maxPayable)
            {
                errors.Add(new ValidationIssue("CUSTOM-01", ValidationSeverity.Error, "cac:LegalMonetaryTotal/cbc:PayableAmount", $"Payable {payable} exceeds limit {maxPayable}.", "CUSTOM"));
            }
        }
    }

    [Fact]
    public void Validate_ReturnsParsedInvoiceOnSuccess()
    {
        using FileStream stream = File.OpenRead(GetBaseExamplePath());

        InvoiceValidationResult result = InvoiceValidator.Validate(stream, ValidationProfile.PeppolBis3);

        Assert.True(result.IsValid);
        Assert.NotNull(result.Invoice);
        Assert.Equal("Snippet1", result.Invoice.Id);
        Assert.Equal(1656.25m, result.Invoice.LegalMonetaryTotal?.PayableAmount?.Value);
    }

    [Fact]
    public void Validate_ReturnsNullInvoiceOnXmlSyntaxError()
    {
        InvoiceValidationResult result = InvoiceValidator.Validate("<Invoice><Broken");

        Assert.False(result.IsValid);
        Assert.Null(result.Invoice);
    }

    [Fact]
    public void Validate_RunsCustomRuleSets_WarningsKeepValidAndErrorsFail()
    {
        string xml = File.ReadAllText(GetBaseExamplePath());

        InvoiceValidationResult warnResult = InvoiceValidator.Validate(
            xml,
            ValidationProfile.PeppolBis3,
            [new WarningOnlyRuleSet()]);

        Assert.True(warnResult.IsValid);
        Assert.Single(warnResult.Warnings, w => w.RuleId == "CUSTOM-WARN");

        InvoiceValidationResult errResult = InvoiceValidator.Validate(
            xml,
            ValidationProfile.PeppolBis3,
            [new RejectHighAmountRuleSet(1000m)]);

        Assert.False(errResult.IsValid);
        Assert.Contains(errResult.Errors, e => e.RuleId == "CUSTOM-01");
    }

    private static string GetBaseExamplePath()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "En16931Sharp.sln")))
        {
            dir = dir.Parent;
        }

        return Path.Combine(dir!.FullName, "specs", "peppol-bis-invoice-3", "rules", "examples", "base-example.xml");
    }
}