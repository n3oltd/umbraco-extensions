using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.PropertyEditors;

namespace N3O.Umbraco.Data.DataTypes;

public class ExternalValueConfigurationEditor : ConfigurationEditor<ExternalValueConfiguration> {
    public ExternalValueConfigurationEditor(IIOHelper ioHelper)
        : base(ioHelper) { }
}
