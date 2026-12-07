using Umbraco.Cms.Core.PropertyEditors;

namespace N3O.Umbraco.Data.DataTypes;

public class ExternalValueConfiguration {
    [ConfigurationField("format")]
    public string Format { get; set; }

    [ConfigurationField("keyAlias")]
    public string KeyAlias { get; set; }

    [ConfigurationField("path")]
    public string Path { get; set; }

    [ConfigurationField("source")]
    public string Source { get; set; }
}
