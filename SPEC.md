# E-Invoicing Native .NET Validator — v0.1 Specification

## 1. Vision & Problem Statement
Build a **100% native, offline, zero-Java C# (.NET 8+) library** for parsing and validating European e-invoices (**EN 16931** and **Peppol BIS Billing 3.0 / UBL 2.1**).

### Why This Exists
Currently, .NET teams validating EN 16931 / Peppol BIS 3.0 invoices must either:
- Run a heavy Java sidecar container (KoSIT / phive) because .NET's `XslCompiledTransform` only supports XSLT 1.0 (while official Schematron rules require XSLT 2.0/3.0),
- Pay for commercial XSLT 3.0 engines, or
- Send sensitive financial invoices to third-party REST APIs.

This library eliminates external runtimes and network calls by compiling/implementing official XSD schemas, code lists, and business rules natively in modern, high-performance C#.

---

## 2. Official Reference Specifications & Test Suites
These public repositories are the ground truth for rules, code lists, and automated test fixtures:

- **CEN EN 16931 (EU Core Standard):** https://github.com/ConnectingEurope/eInvoicing-EN16931
  - `ubl/schematron/` — Core business rules (`EN16931-UBL-model.sch`) and code lists (`codelist/EN16931-UBL-codes.sch`)
  - `ubl/examples/` — Official compliant and non-compliant XML test fixtures
- **OpenPeppol BIS Billing 3.0:** https://github.com/OpenPeppol/peppol-bis-invoice-3
  - `rules/sch/CEN-EN16931-UBL.sch` — Core EN 16931 UBL rules
  - `rules/sch/PEPPOL-EN16931-UBL.sch` — Peppol-specific business rules
  - `structure/syntax/ubl-invoice.xml` & `ubl-creditnote.xml` — Element-to-business-term mappings
  - `rules/unit-*/` — Official positive/negative unit test fixtures per rule
- **OASIS UBL 2.1 XSDs:** Official UBL 2.1 `Invoice` and `CreditNote` XML Schema Definitions.

---

## 3. v0.1 Scope

### In Scope
1. **Immutable Domain Model:** Strongly typed C# `record` types for UBL 2.1 `Invoice` and `CreditNote`, using `decimal` exclusively for all monetary, quantity, and tax calculations.
2. **Fast XML Parser:** Streaming/low-allocation UBL 2.1 XML parser (`XmlReader` / `XDocument`), Native AOT-friendly, zero third-party runtime dependencies.
3. **Layer 1 — Structural Validation (XSD):** Embedded OASIS UBL 2.1 XSD schemas validated natively via `System.Xml.Schema`.
4. **Layer 2 — Native Business Rule Validation:** Pure C# implementations of:
   - EN 16931 UBL rules (`BR-*`, `BR-CO-*`, `BR-S-*`, `BR-Z-*`, `BR-E-*`, `BR-AE-*`, `BR-IC-*`, `BR-G-*`, `BR-O-*`, `BR-IG-*`, `BR-IP-*`)
   - Peppol BIS Billing 3.0 rules (`PEPPOL-EN16931-*`)
   - Embedded official code lists (`FrozenSet<string>`): ISO 4217 currencies, ISO 3166-1 countries, UNCL 5305 VAT categories, EAS endpoint IDs, UN/ECE Rec 20 unit codes, invoice type codes.
5. **Structured Validation Output:** Clean `InvoiceValidationResult` containing `IsValid`, `Errors`, and `Warnings`, where each finding includes `RuleId`, `Severity`, `Path`, `Message`, and `Standard`.
6. **Automated Verification & Benchmarks:**
   - xUnit test suite wired directly to official EN 16931 and OpenPeppol XML test fixtures.
   - `BenchmarkDotNet` suite measuring parse + validate throughput and allocations.

### Explicitly Out of Scope for v0.1 (Planned for v0.2+)
- UN/CEFACT CII syntax (ZUGFeRD / Factur-X)
- PDF/A-3 XML embedding/extraction
- Fluent XML invoice generation/serialization builder
- Peppol AS4 / SMP / SML network transport

---

## 4. Technical Stack & Design Principles
- **Target Framework:** `.NET 8.0` (with multi-targeting to `.NET 9.0` if desired)
- **Dependencies:** Zero external runtime NuGet dependencies in the core library
- **Performance:** `FrozenSet<string>` for code lists, `decimal` for financial math, Native AOT compatible (no runtime reflection/code-emit)
- **API Ergonomics:** Simple, single-entry-point API:
  ```csharp
  var result = InvoiceValidator.Validate(xmlStream, ValidationProfile.PeppolBis3);
  if (!result.IsValid)
  {
      foreach (var error in result.Errors)
          Console.WriteLine($"{error.RuleId}: {error.Message} ({error.Path})");
  }
  ```

---

## 5. Proposed Solution Structure

```text
<ProjectName>/
├── src/
│   └── <ProjectName>/
│       ├── Model/                 # Immutable C# records (Invoice, Party, InvoiceLine, TaxTotal, etc.)
│       ├── Parsing/               # UBL 2.1 XML -> Invoice parser
│       ├── CodeLists/             # FrozenSet<string> official code lists
│       └── Validation/
│           ├── Xsd/               # Embedded UBL 2.1 XSD validator
│           ├── Rules/
│           │   ├── En16931/       # Native BR-* rules grouped by spec category
│           │   └── Peppol/        # Native PEPPOL-EN16931-* rules
│           ├── InvoiceValidationResult.cs
│           └── InvoiceValidator.cs
├── tests/
│   └── <ProjectName>.Tests/       # xUnit + official EN 16931 & Peppol XML fixtures
├── benchmarks/
│   └── <ProjectName>.Benchmarks/  # BenchmarkDotNet
└── tools/
    └── <ProjectName>.CodeGen/     # CLI tool to generate CodeLists from official spec XMLs
```

---

## 6. Phased Milestones
1. **Milestone 1 (Skeleton & End-to-End Loop):** Create solution, embed UBL 2.1 XSDs, parse a minimal Peppol UBL `Invoice`, validate XSD + first 10 `BR-*` rules, pass initial official example tests.
2. **Milestone 2 (Code Lists & Full Parser):** Complete UBL 2.1 `Invoice` + `CreditNote` domain model and parser; build `CodeGen` tool to generate all official `FrozenSet<string>` code lists.
3. **Milestone 3 (EN 16931 Core Rules):** Implement all `CEN-EN16931-UBL` rules and achieve 100% pass rate against `ConnectingEurope/eInvoicing-EN16931` UBL test fixtures.
4. **Milestone 4 (Peppol BIS 3.0 Rules):** Implement all `PEPPOL-EN16931-UBL` rules and achieve 100% pass rate against `OpenPeppol/peppol-bis-invoice-3` unit test fixtures.
5. **Milestone 5 (Polish & Release v0.1):** Add `BenchmarkDotNet` results, XML doc comments, README with benchmarks, and publish `v0.1.0` to GitHub + NuGet.
