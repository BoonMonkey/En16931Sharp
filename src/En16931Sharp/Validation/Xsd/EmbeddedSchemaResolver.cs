using System.Reflection;
using System.Xml;
using System.IO.Compression;

namespace En16931Sharp.Validation.Xsd;

internal sealed class EmbeddedSchemaResolver : XmlResolver
{
  private const string ResourcePrefix = "En16931Sharp.Validation.Xsd.Schemas.";
  private static readonly Assembly Assembly = typeof(EmbeddedSchemaResolver).Assembly;

  public override Uri ResolveUri(Uri? baseUri, string? relativeUri)
  {
    if (baseUri is not null && !string.IsNullOrEmpty(relativeUri))
    {
      return new Uri(baseUri, relativeUri);
    }

    return base.ResolveUri(baseUri, relativeUri);
  }

  public override object? GetEntity(Uri absoluteUri, string? role, Type? ofObjectToReturn)
  {
    ArgumentNullException.ThrowIfNull(absoluteUri);

    if (!string.Equals(absoluteUri.Scheme, "embedded", StringComparison.OrdinalIgnoreCase))
    {
      throw new XmlException($"External schema resolution is disabled: {absoluteUri}");
    }

    string resourcePath = absoluteUri.AbsolutePath.TrimStart('/').Replace('/', '.');
    string resourceName = ResourcePrefix + resourcePath + ".gz";

    Stream compressed = Assembly.GetManifestResourceStream(resourceName)
      ?? throw new XmlException($"Embedded XSD resource not found: {resourceName}");

    return new GZipStream(compressed, CompressionMode.Decompress);
  }
}