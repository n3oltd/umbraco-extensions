using System.Collections.Generic;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Services;
using UmbracoPropertyEditors = Umbraco.Cms.Core.Constants.PropertyEditors;

namespace N3O.Umbraco.DataTypes;

public class ToggleDataTypeDesigner : DataTypeDesigner {
    private bool _defaultOn;
    private string _labelOff;
    private string _labelOn;

    public ToggleDataTypeDesigner(IDataTypeService dataTypeService,
                                  IDataTypeContainerService dataTypeContainerService,
                                  PropertyEditorCollection propertyEditors,
                                  IConfigurationEditorJsonSerializer configurationEditorJsonSerializer)
        : base(dataTypeService, dataTypeContainerService, propertyEditors, configurationEditorJsonSerializer) { }

    public ToggleDataTypeDesigner DefaultOn() {
        _defaultOn = true;

        return this;
    }

    public ToggleDataTypeDesigner Labels(string on, string off) {
        _labelOn = on;
        _labelOff = off;

        return this;
    }

    protected override object BuildConfiguration(IDataType existing) {
        var showLabels = _labelOn != null && _labelOff != null;

        if (!_defaultOn && !showLabels) {
            return null;
        }

        var configuration = new Dictionary<string, object>();

        configuration["default"] = _defaultOn;

        if (showLabels) {
            configuration["labelOn"] = _labelOn;
            configuration["labelOff"] = _labelOff;
            configuration["showLabels"] = true;
        }

        return configuration;
    }

    protected override string EditorAlias => UmbracoPropertyEditors.Aliases.Boolean;

    protected override string EditorUiAlias => "Umb.PropertyEditorUi.Toggle";
}
