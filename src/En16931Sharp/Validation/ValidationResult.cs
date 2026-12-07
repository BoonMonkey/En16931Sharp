using En16931Sharp.Model;
namespace En16931Sharp.Validation;

public enum ValidationProfile
{
  En16931,
  PeppolBis3
}

public enum ValidationSeverity
{
  Error,
  Warning
}

public sealed record ValidationIssue(
  string RuleId,
  ValidationSeverity Severity,
  string Path,
  string Message,
  string Standard
);

public sealed record InvoiceValidationResult(
  IReadOnlyList<ValidationIssue> Errors,
  IReadOnlyList<ValidationIssue> Warnings,
  Invoice? Invoice = null)
{
  public bool IsValid => Errors.Count == 0;
}