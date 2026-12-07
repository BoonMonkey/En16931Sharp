using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;
using En16931Sharp.Validation;

BenchmarkRunner.Run<InvoiceValidationBenchmarks>();

[MemoryDiagnoser]
public class InvoiceValidationBenchmarks
{
    private byte[] _baseExampleBytes = null!;

    [GlobalSetup]
    public void Setup()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "En16931Sharp.sln")))
        {
            dir = dir.Parent;
        }

        string path = Path.Combine(dir!.FullName, "specs", "peppol-bis-invoice-3", "rules", "examples", "base-example.xml");
        _baseExampleBytes = File.ReadAllBytes(path);

        // Warm up one-time XSD compilation & FrozenSet initialization
        using var warmup = new MemoryStream(_baseExampleBytes, writable: false);
        _ = InvoiceValidator.Validate(warmup, ValidationProfile.PeppolBis3);
    }

    [Benchmark]
    public InvoiceValidationResult ValidateEn16931()
    {
        using var stream = new MemoryStream(_baseExampleBytes, writable: false);
        return InvoiceValidator.Validate(stream, ValidationProfile.En16931);
    }

    [Benchmark]
    public InvoiceValidationResult ValidatePeppolBis3()
    {
        using var stream = new MemoryStream(_baseExampleBytes, writable: false);
        return InvoiceValidator.Validate(stream, ValidationProfile.PeppolBis3);
    }
}
