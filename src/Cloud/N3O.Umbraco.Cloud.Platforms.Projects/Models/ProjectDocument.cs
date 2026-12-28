using N3O.Umbraco.Search.Typesense;
using N3O.Umbraco.Search.Typesense.Attributes;
using N3O.Umbraco.Search.Typesense.Models;
using NodaTime;
using System.Collections.Generic;
using Typesense;

namespace N3O.Umbraco.Cloud.Platforms.Projects.Models;

[Collection("Projects", 2)]
public class ProjectDocument : SearchDocument {
    [Field("code", FieldType.String, true, true)]
    public string Code { get; set; }

    [Field(TypesenseConstants.Fields.CollectionIds, FieldType.StringArray, false, true)]
    public IEnumerable<string> CollectionIds { get; set; }

    [Field("created_at", FieldType.Int64, true, true, sort: true)]
    public Instant CreatedAt { get; set; }

    [Field("fund_dimension_1", FieldType.StringArray, false, true, facet: true)]
    public IEnumerable<string> FundDimension1 { get; set; }

    [Field("fund_dimension_2", FieldType.StringArray, false, true, facet: true)]
    public IEnumerable<string> FundDimension2 { get; set; }

    [Field("fund_dimension_3", FieldType.StringArray, false, true, facet: true)]
    public IEnumerable<string> FundDimension3 { get; set; }

    [Field("fund_dimension_4", FieldType.StringArray, false, true, facet: true)]
    public IEnumerable<string> FundDimension4 { get; set; }

    [Field("name", FieldType.String, false, true, sort: true)]
    public string Name { get; set; }

    [Field("page_url", FieldType.String, true, true)]
    public string PageUrl { get; set; }

    [Field("sort_order", FieldType.Int32, true, true, sort: true)]
    public int SortOrder { get; set; }

    [Field("summary", FieldType.String, false, true)]
    public string Summary { get; set; }

    [Field("thumbnail_url", FieldType.String, false, false)]
    public string ThumbnailUrl { get; set; }

    [Field("title", FieldType.String, false, true, sort: true)]
    public string Title { get; set; }
}
