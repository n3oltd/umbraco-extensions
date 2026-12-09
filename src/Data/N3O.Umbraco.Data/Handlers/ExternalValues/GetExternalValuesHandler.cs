using N3O.Umbraco.Data.DataTypes;
using N3O.Umbraco.Data.Models;
using N3O.Umbraco.Data.Queries;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Localization;
using N3O.Umbraco.Mediator;
using NodaTime;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Umbraco.Cms.Core.Services;
using Umbraco.Extensions;
using OurDataTypes = N3O.Umbraco.Data.Lookups.DataTypes;

namespace N3O.Umbraco.Data.Handlers;

public class GetExternalValuesHandler :
    IRequestHandler<GetExternalValuesQuery, None, IEnumerable<ExternalValueRes>> {
    private readonly IContentService _contentService;
    private readonly IDataTypeService _dataTypeService;
    private readonly IExternalValues _externalValues;
    private readonly IFormatter _formatter;

    public GetExternalValuesHandler(IContentService contentService,
                                    IDataTypeService dataTypeService,
                                    IExternalValues externalValues,
                                    IFormatter formatter) {
        _contentService = contentService;
        _dataTypeService = dataTypeService;
        _externalValues = externalValues;
        _formatter = formatter;
    }

    public async Task<IEnumerable<ExternalValueRes>> Handle(GetExternalValuesQuery req,
                                                           CancellationToken cancellationToken) {
        var content = req.ContentId.Run(_contentService.GetById, true);
        var properties = content.Properties
                                .Where(x => x.PropertyType
                                             .PropertyEditorAlias
                                             .EqualsInvariant(DataConstants.PropertyEditorAliases.ExternalValue))
                                .ToList();

        var res = new List<ExternalValueRes>();

        foreach (var property in properties) {
            var dataType = await _dataTypeService.GetAsync(property.PropertyType.DataTypeKey);
            var configuration = dataType.ConfigurationAs<ExternalValueConfiguration>();

            if (!content.HasProperty(configuration.KeyAlias)) {
                throw new Exception($"{configuration.KeyAlias} is not a property of {content.ContentType.Alias}");
            }

            var key = content.GetValue(configuration.KeyAlias)?.ToString();
            var value = await _externalValues.GetRecordValueAsync(configuration, key);

            var externalValueRes = new ExternalValueRes();
            externalValueRes.Alias = property.Alias;
            externalValueRes.Text = ToText(value);

            res.Add(externalValueRes);
        }

        return res;
    }

    private string ToText(object value) {
        switch (value) {
            case decimal number when number == decimal.Truncate(number):
                return OurDataTypes.Integer.ToText(_formatter, (long) number);

            case decimal number:
                return OurDataTypes.Decimal.ToText(_formatter, number);

            case LocalDate date:
                return OurDataTypes.Date.ToText(_formatter, date);

            default:
                return value?.ToString();
        }
    }
}
