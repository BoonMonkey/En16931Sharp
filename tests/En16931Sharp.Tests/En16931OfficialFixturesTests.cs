using En16931Sharp.Validation;

namespace En16931Sharp.Tests;

public sealed class En16931OfficialFixturesTests
{
    public static IEnumerable<object[]> PeppolExamples()
    {
        string dir = Path.Combine(GetRepoRoot(), "specs", "peppol-bis-invoice-3", "rules", "examples");
        foreach (string file in Directory.GetFiles(dir, "*.xml").OrderBy(f => f))
        {
            yield return [Path.GetFileName(file), file];
        }
    }

    public static IEnumerable<object[]> CenValidExamples()
    {
        string dir = Path.Combine(GetRepoRoot(), "specs", "eInvoicing-EN16931", "ubl", "examples");
        foreach (string file in Directory.GetFiles(dir, "*.xml").OrderBy(f => f))
        {
            string name = Path.GetFileName(file);
            yield return [name, file];
        }
    }

    [Theory]
    [MemberData(nameof(PeppolExamples))]
    public void OfficialPeppolExamples_PassEn16931Validation(string fileName, string fullPath)
    {
        using FileStream stream = File.OpenRead(fullPath);
        InvoiceValidationResult result = InvoiceValidator.Validate(stream, ValidationProfile.En16931);

        Assert.True(result.IsValid, $"{fileName} failed:{Environment.NewLine}{string.Join(Environment.NewLine, result.Errors)}");
    }

    [Theory]
    [MemberData(nameof(CenValidExamples))]
    public void OfficialCenEn16931Examples_PassEn16931Validation(string fileName, string fullPath)
    {
        using FileStream stream = File.OpenRead(fullPath);
        InvoiceValidationResult result = InvoiceValidator.Validate(stream, ValidationProfile.En16931);

        Assert.True(result.IsValid, $"{fileName} failed:{Environment.NewLine}{string.Join(Environment.NewLine, result.Errors)}");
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