# En16931Sharp

**Native, zero-Java, zero-dependency, offline `.NET 8+` library for parsing and validating European e-invoices (EN 16931 and Peppol BIS Billing 3.0 / UBL 2.1).**

No Java sidecar containers. No Node.js / SaxonJS bridge. No external `.sch` files to manage on disk. Native AOT compatible.

## Installation

```bash
dotnet add package En16931Sharp
```

## Quick Start

```csharp
using En16931Sharp.Validation;

// Validate from a Stream (non-seekable streams supported; stream is not closed)
using FileStream stream = File.OpenRead("invoice.xml");
InvoiceValidationResult result = InvoiceValidator.Validate(stream, ValidationProfile.PeppolBis3);

// Or validate from an in-memory XML string
InvoiceValidationResult stringResult = InvoiceValidator.Validate(xmlString, ValidationProfile.En16931);

if (!result.IsValid)
{
    foreach (ValidationIssue error in result.Errors)
    {
        Console.WriteLine($"[{error.Standard}] {error.RuleId}: {error.Message} ({error.Path})");
    }
}
```

## What's Included

- **Single-pass streaming `XmlReader` parser + XSD validator:** All 16 official OASIS UBL 2.1 XSDs (`Invoice` and `CreditNote`) are embedded directly in the assembly with a locked-down offline `XmlResolver` (`DtdProcessing.Prohibit` on untrusted input).
- **Zero external runtime dependencies:** Built purely on the .NET 8 BCL (`System.Xml`, `System.Xml.Schema`, `System.Collections.Frozen`, `decimal`).
- **Native EN 16931 rules:** `BR-*`, `BR-CO-*` (with XPath 2.0 `MidpointRounding.ToPositiveInfinity` rounding), `BR-DEC-*`, `BR-CL-*`, and all 9 VAT category rule sets (`BR-S`, `BR-Z`, `BR-E`, `BR-AE`, `BR-IC`, `BR-G`, `BR-O`, `BR-IG`, `BR-IP`).
- **Native Peppol BIS Billing 3.0 rules:** `PEPPOL-EN16931-*` business rules, empty-element detection (`R008`), strict `YYYY-MM-DD` date checks (`F001`), VATEX category checks, and line/allowance math.
- **17 embedded `FrozenSet<string>` official code lists:** ISO 4217 currencies, ISO 3166-1 countries, UNCL 5305 VAT categories, EAS endpoint schemes, ISO 6523 ICD schemes, UN/ECE Rec 20 units, VATEX codes, UNCL 1001/2005/4461/5189/7161/7143, MIME codes.
- **Spec-verified:** 254 automated xUnit tests verified directly against official `ConnectingEurope/eInvoicing-EN16931` and `OpenPeppol/peppol-bis-invoice-3` fixtures.
- **Typed `Invoice` output & extensibility:** `InvoiceValidator.Validate` returns the parsed `Invoice` record in the same single pass, and `IInvoiceRuleSet` lets you plug in custom or national rule sets.
- **Compact footprint:** Gzip-compressed embedded XSDs keep the entire assembly under ~460 KB.


### Reading Parsed Invoice Data & Custom Rules

```csharp
// Access the strongly-typed parsed Invoice record from the same single pass
if (result.Invoice is { } invoice)
{
    Console.WriteLine($"Invoice {invoice.Id}, Payable: {invoice.LegalMonetaryTotal?.PayableAmount}");
}

// Plug in custom rule sets via IInvoiceRuleSet
var customResult = InvoiceValidator.Validate(
    xmlString,
    ValidationProfile.PeppolBis3,
    additionalRules: [new MyCustomRuleSet()]);
```

## Benchmarks

Measured with `BenchmarkDotNet` on `.NET 8.0` validating the official Peppol BIS Billing 3.0 `base-example.xml` (full OASIS UBL 2.1 XSD + streaming parse + all EN 16931 & Peppol rules):

| Method | Mean | Allocated |
|---|---:|---:|
| `ValidateEn16931` | **148.0 µs** (~6,750 invoices/sec) | **80.97 KB** |
| `ValidatePeppolBis3` | **144.8 µs** (~6,900 invoices/sec) | **81.70 KB** |

## License

MIT — see [LICENSE](LICENSE).

## Roadmap & Extensions

The core UBL 2.1 / EN 16931 / Peppol BIS 3.0 validator is MIT-licensed and free. Planned extension packages (via `IInvoiceRuleSet` and companion packages) include:

- **UN/CEFACT CII** (Factur-X / ZUGFeRD) & PDF/A-3 extraction
- **National CIUS rule packs** (Germany XRechnung, Netherlands NLCIUS, Nordics, Italy)
- **Fluent XML Builder** for generating compliant UBL 2.1 / CII invoices

Need one of these for your stack or commercial SLA support? [Open an issue](https://github.com/BoonMonkey/En16931Sharp/issues) to let us know what you're targeting.