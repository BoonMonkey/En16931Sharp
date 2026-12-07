using En16931Sharp.Model;

namespace En16931Sharp.Validation;

/// <summary>
/// Extension hook for plugging additional validation rule sets (such as national CIUS
/// profiles or custom business rules) into <see cref="InvoiceValidator"/>.
/// </summary>
public interface IInvoiceRuleSet
{
    /// <summary>
    /// Validates a parsed <see cref="Invoice"/> and appends any findings to
    /// <paramref name="errors"/> or <paramref name="warnings"/>.
    /// </summary>
    void Validate(Invoice invoice, ICollection<ValidationIssue> errors, ICollection<ValidationIssue> warnings);
}