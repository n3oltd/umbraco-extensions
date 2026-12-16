using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Strings;

namespace N3O.Umbraco.Data.DataTypes;

public class ExternalValueValueEditor : DataValueEditor {
    public ExternalValueValueEditor(IShortStringHelper shortStringHelper,
                                    IJsonSerializer jsonSerializer,
                                    IIOHelper ioHelper,
                                    DataEditorAttribute attribute)
        : base(shortStringHelper, jsonSerializer, ioHelper, attribute) { }

    public override bool IsReadOnly => true;
}
