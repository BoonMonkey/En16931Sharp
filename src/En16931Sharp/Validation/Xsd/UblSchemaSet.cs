using System.Xml;
using System.Xml.Schema;

namespace En16931Sharp.Validation.Xsd;

internal static class UblSchemaSet
{
  private static readonly Lazy<XmlSchemaSet> CompiledSchemas = new(LoadSchemas);
  public static XmlSchemaSet Instance => CompiledSchemas.Value;

  private static XmlSchemaSet LoadSchemas()
  {
    var resolver = new EmbeddedSchemaResolver();
    var schemas = new XmlSchemaSet
    {
      XmlResolver = resolver
    };

    AddSchema(schemas, resolver, "maindoc/UBL-Invoice-2.1.xsd");
    AddSchema(schemas, resolver, "maindoc/UBL-CreditNote-2.1.xsd");

    schemas.Compile();
    return schemas;
  }

  private static void AddSchema(XmlSchemaSet schemas, EmbeddedSchemaResolver resolver, string relativePath)
  {
    var uri = new Uri($"embedded://en16931sharp/{relativePath}");
    using var stream = (Stream)resolver.GetEntity(uri, null, typeof(Stream))!;
    var settings = new XmlReaderSettings
    {
      DtdProcessing = DtdProcessing.Ignore,
      XmlResolver = resolver
    };

    using var reader = XmlReader.Create(stream, settings, uri.AbsoluteUri);
    schemas.Add(null, reader);
  }
}