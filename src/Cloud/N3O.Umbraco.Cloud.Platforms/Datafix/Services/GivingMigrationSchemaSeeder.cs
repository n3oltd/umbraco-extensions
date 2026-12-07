using N3O.Umbraco.Cloud.Platforms.Models;
using N3O.Umbraco.DataTypes;
using System.Collections.Generic;
using System.Linq;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using DataTypeNames = N3O.Umbraco.Cloud.Platforms.PlatformsSchemaConstants.DataTypes;

namespace N3O.Umbraco.Cloud.Platforms;

public class GivingMigrationSchemaSeeder : IGivingMigrationSchemaSeeder {
    private static readonly string[] ElementTypeAliases = [
        PlatformsConstants.DonationFormItems.Campaign,
        PlatformsConstants.DonationFormItems.Offering
    ];

    private readonly IContentTypeService _contentTypeService;
    private readonly IPlatformsContentTypeSeeder _contentTypeSeeder;
    private readonly IDataTypeEditor _dataTypeEditor;
    private readonly IDataTypeService _dataTypeService;
    private readonly IPlatformsDataTypeSeeder _dataTypeSeeder;

    public GivingMigrationSchemaSeeder(IContentTypeService contentTypeService,
                                       IPlatformsContentTypeSeeder contentTypeSeeder,
                                       IDataTypeEditor dataTypeEditor,
                                       IDataTypeService dataTypeService,
                                       IPlatformsDataTypeSeeder dataTypeSeeder) {
        _contentTypeService = contentTypeService;
        _contentTypeSeeder = contentTypeSeeder;
        _dataTypeEditor = dataTypeEditor;
        _dataTypeService = dataTypeService;
        _dataTypeSeeder = dataTypeSeeder;
    }

    public GivingMigrationSeedRes Seed() {
        var res = new GivingMigrationSeedRes();

        res.DataTypeName = DataTypeNames.DonationFormList;
        res.AlreadyExisted = FindDonationFormList() != null;

        _dataTypeSeeder.Seed();
        _contentTypeSeeder.Seed();
        _dataTypeSeeder.SeedDonationFormList();

        var dataType = FindDonationFormList();

        res.DataTypeName = dataType?.Name ?? DataTypeNames.DonationFormList;
        res.Exists = dataType != null;
        res.PropertyEditorAlias = dataType?.EditorAlias;
        res.MissingElementTypes = GetMissingElementTypes();

        if (!res.Exists) {
            res.Message = "The donation form picker could not be seeded, so the properties holding a legacy form " +
                          "cannot be repointed";
        } else {
            res.Message = GivingMigrationDataTypes.CheckDonationFormList(dataType, _contentTypeService);
        }

        return res;
    }

    private IDataType FindDonationFormList() {
        return GivingMigrationDataTypes.FindDonationFormList(_dataTypeService, _dataTypeEditor);
    }

    private IReadOnlyList<string> GetMissingElementTypes() {
        return ElementTypeAliases.Where(x => _contentTypeService.Get(x) == null).ToList();
    }
}
