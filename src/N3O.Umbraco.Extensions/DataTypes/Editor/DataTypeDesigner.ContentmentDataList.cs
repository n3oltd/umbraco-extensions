using N3O.Umbraco.Extensions;
using System;
using System.Collections.Generic;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Services;

namespace N3O.Umbraco.DataTypes;

public class ContentmentDataListDataTypeDesigner : DataTypeDesigner {
    private const string CheckboxListEditor =
        "Umbraco.Community.Contentment.DataEditors.CheckboxListDataListEditor, Umbraco.Community.Contentment";
    private const string ItemPickerEditor =
        "Umbraco.Community.Contentment.DataEditors.ItemPickerDataListEditor, Umbraco.Community.Contentment";

    private bool _allowClear;
    private Type _dataSourceType;
    private bool _enableMultiple;
    private int _maxItems;
    private bool _useCheckboxList;

    public ContentmentDataListDataTypeDesigner(IDataTypeService dataTypeService,
                                               IDataTypeContainerService dataTypeContainerService,
                                               PropertyEditorCollection propertyEditors,
                                               IConfigurationEditorJsonSerializer configurationEditorJsonSerializer)
        : base(dataTypeService, dataTypeContainerService, propertyEditors, configurationEditorJsonSerializer) { }

    public ContentmentDataListDataTypeDesigner AllowClear() {
        _allowClear = true;

        return this;
    }

    public ContentmentDataListDataTypeDesigner AllowMultiple() {
        _enableMultiple = true;

        return this;
    }

    public ContentmentDataListDataTypeDesigner DataSource<TDataSource>() where TDataSource : IContentmentDataSource {
        return DataSource(typeof(TDataSource));
    }

    public ContentmentDataListDataTypeDesigner DataSource(Type dataSourceType) {
        _dataSourceType = dataSourceType;

        return this;
    }

    public ContentmentDataListDataTypeDesigner Limit(int maxItems) {
        _maxItems = maxItems;

        return this;
    }

    public ContentmentDataListDataTypeDesigner UseCheckboxList() {
        _useCheckboxList = true;

        return this;
    }

    protected override object BuildConfiguration(IDataType existing) {
        if (!_dataSourceType.HasValue()) {
            throw new Exception($"Data list {Name.Quote()} has no data source");
        }

        var listEditor = new Dictionary<string, object>();

        listEditor["key"] = _useCheckboxList ? CheckboxListEditor : ItemPickerEditor;
        listEditor["value"] = _useCheckboxList ? BuildCheckboxListConfiguration() : BuildItemPickerConfiguration();

        var configuration = new Dictionary<string, object>();

        configuration["dataSource"] = BuildContentmentDataSource(_dataSourceType, new Dictionary<string, object>());
        configuration["listEditor"] = new[] { listEditor };
        configuration["preview"] = null;

        return configuration;
    }

    private Dictionary<string, object> BuildCheckboxListConfiguration() {
        var configuration = new Dictionary<string, object>();

        configuration["checkAll"] = "0";
        configuration["showDescriptions"] = "0";
        configuration["showIcons"] = "0";
        configuration["allowClear"] = _allowClear ? "1" : "0";

        return configuration;
    }

    private Dictionary<string, object> BuildItemPickerConfiguration() {
        var listEditorValue = new Dictionary<string, object>();

        listEditorValue["overlaySize"] = "small";
        listEditorValue["listType"] = "list";
        listEditorValue["defaultIcon"] = "icon-document";
        listEditorValue["enableFilter"] = "1";
        listEditorValue["maxItems"] = _maxItems;
        listEditorValue["allowClear"] = _allowClear ? "1" : "0";

        if (_enableMultiple) {
            listEditorValue["enableMultiple"] = "1";
        }

        return listEditorValue;
    }

    protected override string EditorAlias => "Umbraco.Community.Contentment.DataList";

    protected override string EditorUiAlias => "Umb.Contentment.PropertyEditorUi.DataList";
}
