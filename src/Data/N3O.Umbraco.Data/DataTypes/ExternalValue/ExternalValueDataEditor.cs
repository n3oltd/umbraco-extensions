using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.PropertyEditors;

namespace N3O.Umbraco.Data.DataTypes;

[DataEditor(DataConstants.PropertyEditorAliases.ExternalValue, ValueEditorIsReusable = true)]
public class ExternalValueDataEditor : DataEditor {
    private readonly IIOHelper _ioHelper;

    public ExternalValueDataEditor(IDataValueEditorFactory dataValueEditorFactory, IIOHelper ioHelper)
        : base(dataValueEditorFactory) {
        _ioHelper = ioHelper;

        SupportsReadOnly = true;
    }

    protected override IConfigurationEditor CreateConfigurationEditor() {
        return new ExternalValueConfigurationEditor(_ioHelper);
    }

    protected override IDataValueEditor CreateValueEditor() {
        return DataValueEditorFactory.Create<ExternalValueValueEditor>(Attribute);
    }
}
