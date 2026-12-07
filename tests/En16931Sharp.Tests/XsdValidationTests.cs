using System.Text;
using En16931Sharp.Validation;

namespace En16931Sharp.Tests;

public sealed class XsdValidationTests
{
  [Theory]
  [InlineData("base-example.xml")]
  [InlineData("base-creditnote-correction.xml")]
  public void OfficialPeppolExamples_PassXsdValidation(string fileName)
  {
    string path = Path.Combine(GetRepoRoot(), "specs", "peppol-bis-invoice-3", "rules", "examples", fileName);
    using FileStream stream = File.OpenRead(path);

    InvoiceValidationResult result = InvoiceValidator.Validate(stream);

    Assert.True(result.IsValid, string.Join(Environment.NewLine, result.Errors));
    Assert.Empty(result.Errors);
  }

  [Fact]
  public void MalformedXml_ReturnsXmlSyntaxError()
  {
    using var stream = new MemoryStream(Encoding.UTF8.GetBytes("<Invoice><Unclosed"));

    InvoiceValidationResult result = InvoiceValidator.Validate(stream);

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.RuleId == "XML-SYNTAX");
  }

  [Fact]
  public void InvalidUblElement_ReturnsXsdError()
  {
    const string xml = """
      <Invoice xmlns="urn:oasis:names:specification:ubl:schema:xsd:Invoice-2">
        <NotARealUblElement>123</NotARealUblElement>
      </Invoice>
    """;
    using var stream = new MemoryStream(Encoding.UTF8.GetBytes(xml));

    InvoiceValidationResult result = InvoiceValidator.Validate(stream);

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.RuleId == "UBL-XSD");
  }

  private static string GetRepoRoot()
  {
    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "En16931Sharp.sln")))
    {
      dir = dir.Parent;
    }

    return dir?.FullName ?? throw new DirectoryNotFoundException("Could not locate En16931Sharp.sln");
  }
}