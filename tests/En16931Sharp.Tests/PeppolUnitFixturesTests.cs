using System.Text;
using System.Xml.Linq;
using En16931Sharp.Validation;

namespace En16931Sharp.Tests;

public sealed class PeppolUnitFixturesTests
{
    private static readonly XNamespace Vefa = "http://difi.no/xsd/vefa/validator/1.0";

    private static readonly string[] ImplementedRuleFiles =
    [
        "PEPPOL-EN16931-CL001.xml",
        "PEPPOL-EN16931-CL002.xml",
        "PEPPOL-EN16931-CL003.xml",
        "PEPPOL-EN16931-CL006.xml",
        "PEPPOL-EN16931-CL007.xml",
        "PEPPOL-EN16931-CL008.xml",
        "PEPPOL-EN16931-F001.xml",
        "PEPPOL-EN16931-P0100.xml",
        "PEPPOL-EN16931-P0101.xml",
        "PEPPOL-EN16931-P0104.xml",
        "PEPPOL-EN16931-P0105.xml",
        "PEPPOL-EN16931-P0106.xml",
        "PEPPOL-EN16931-P0107.xml",
        "PEPPOL-EN16931-P0108.xml",
        "PEPPOL-EN16931-P0109.xml",
        "PEPPOL-EN16931-P0110.xml",
        "PEPPOL-EN16931-P0111.xml",
        "PEPPOL-EN16931-P0112.xml",
        "PEPPOL-EN16931-R001.xml",
        "PEPPOL-EN16931-R002.xml",
        "PEPPOL-EN16931-R003.xml",
        "PEPPOL-EN16931-R004.xml",
        "PEPPOL-EN16931-R005.xml",
        "PEPPOL-EN16931-R007.xml",
        "PEPPOL-EN16931-R010.xml",
        "PEPPOL-EN16931-R020.xml",
        "PEPPOL-EN16931-R040.xml",
        "PEPPOL-EN16931-R041.xml",
        "PEPPOL-EN16931-R042.xml",
        "PEPPOL-EN16931-R043.xml",
        "PEPPOL-EN16931-R044.xml",
        "PEPPOL-EN16931-R046.xml",
        "PEPPOL-EN16931-R051.xml",
        "PEPPOL-EN16931-R053.xml",
        "PEPPOL-EN16931-R054.xml",
        "PEPPOL-EN16931-R055.xml",
        "PEPPOL-EN16931-R061.xml",
        "PEPPOL-EN16931-R080.xml",
        "PEPPOL-EN16931-R100.xml",
        "PEPPOL-EN16931-R101.xml",
        "PEPPOL-EN16931-R110.xml",
        "PEPPOL-EN16931-R111.xml",
        "PEPPOL-EN16931-R120.xml",
        "PEPPOL-EN16931-R121.xml",
        "PEPPOL-EN16931-R130.xml",
    ];

    public static IEnumerable<object[]> PeppolExamples()
    {
        string dir = Path.Combine(GetRepoRoot(), "specs", "peppol-bis-invoice-3", "rules", "examples");
        foreach (string file in Directory.GetFiles(dir, "*.xml").OrderBy(f => f))
        {
            yield return [Path.GetFileName(file), file];
        }
    }

    public static IEnumerable<object[]> VefaUnitTests()
    {
        string dir = Path.Combine(GetRepoRoot(), "specs", "peppol-bis-invoice-3", "rules", "unit-UBL-PEPPOL");
        foreach (string fileName in ImplementedRuleFiles)
        {
            string fullPath = Path.Combine(dir, fileName);
            XDocument doc = XDocument.Load(fullPath);
            int index = 0;

            foreach (XElement test in doc.Root!.Elements(Vefa + "test"))
            {
                index++;
                XElement? assert = test.Element(Vefa + "assert");
                XElement? payload = test.Elements().FirstOrDefault(e => e.Name != Vefa + "assert");
                if (assert is null || payload is null) continue;

                string[] expectedSuccess = assert.Elements(Vefa + "success").Select(e => e.Value.Trim()).ToArray();
                string[] expectedError = assert.Elements(Vefa + "error").Select(e => e.Value.Trim()).ToArray();

                yield return [$"{fileName}#{index}", payload.ToString(SaveOptions.DisableFormatting), expectedSuccess, expectedError];
            }
        }
    }

    [Theory]
    [MemberData(nameof(PeppolExamples))]
    public void OfficialPeppolExamples_PassPeppolBis3Validation(string fileName, string fullPath)
    {
        using FileStream stream = File.OpenRead(fullPath);
        InvoiceValidationResult result = InvoiceValidator.Validate(stream, ValidationProfile.PeppolBis3);

        Assert.True(result.IsValid, $"{fileName} failed:{Environment.NewLine}{string.Join(Environment.NewLine, result.Errors)}");
    }

    [Theory]
    [MemberData(nameof(VefaUnitTests))]
    public void OfficialVefaUnitTests_MatchExpectedRuleOutcomes(
        string testId,
        string xmlPayload,
        string[] expectedSuccess,
        string[] expectedError)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(xmlPayload));
        InvoiceValidationResult result = InvoiceValidator.Validate(stream, ValidationProfile.PeppolBis3);

        foreach (string ruleId in expectedSuccess)
        {
            Assert.True(
                !result.Errors.Any(e => e.RuleId == ruleId),
                $"{testId}: expected SUCCESS for {ruleId}, but it fired.");
        }

        foreach (string ruleId in expectedError)
        {
            Assert.True(
                result.Errors.Any(e => e.RuleId == ruleId),
                $"{testId}: expected ERROR for {ruleId}, but it did not fire. Actual errors: {string.Join(", ", result.Errors.Select(e => e.RuleId))}");
        }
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
