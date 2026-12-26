using N3O.Umbraco.Search.Typesense;
using N3O.Umbraco.Search.Typesense.Attributes;
using N3O.Umbraco.Search.Typesense.Models;
using NodaTime;
using System.Collections.Generic;
using Typesense;

namespace N3O.Umbraco.Cloud.Platforms.Projects.Models;

[Collection("Projects", 1)]
public class ProjectDocument : SearchDocument {
    [Field("beneficiary_groups", FieldType.StringArray, false, true, facet: true)]
    public IEnumerable<string> BeneficiaryGroups { get; set; }

    [Field("code", FieldType.String, true, true)]
    public string Code { get; set; }

    [Field(TypesenseConstants.Fields.CollectionIds, FieldType.StringArray, false, true)]
    public IEnumerable<string> CollectionIds { get; set; }

    [Field("country", FieldType.String, false, true, facet: true)]
    public string Country { get; set; }

    [Field("created_at", FieldType.Int64, true, true, sort: true)]
    public Instant CreatedAt { get; set; }

    [Field("delivery_weeks", FieldType.Int32, false, true, facet: true, sort: true)]
    public int? DeliveryWeeks { get; set; }

    [Field("end", FieldType.Int64, false, true, sort: true)]
    public LocalDate? End { get; set; }

    [Field("name", FieldType.String, false, true, sort: true)]
    public string Name { get; set; }

    [Field("page_url", FieldType.String, true, true)]
    public string PageUrl { get; set; }

    [Field("people_helped", FieldType.Int32, false, true, facet: true, sort: true)]
    public int? PeopleHelped { get; set; }

    [Field("project_type", FieldType.String, false, true, facet: true)]
    public string ProjectType { get; set; }

    [Field("region", FieldType.String, false, true, facet: true)]
    public string Region { get; set; }

    [Field("sort_order", FieldType.Int32, true, true, sort: true)]
    public int SortOrder { get; set; }

    [Field("start", FieldType.Int64, false, true, sort: true)]
    public LocalDate? Start { get; set; }

    [Field("stipulations", FieldType.StringArray, false, true, facet: true)]
    public IEnumerable<string> Stipulations { get; set; }

    [Field("summary", FieldType.String, false, true)]
    public string Summary { get; set; }

    [Field("theme", FieldType.String, false, true, facet: true)]
    public string Theme { get; set; }

    [Field("thumbnail_url", FieldType.String, false, false)]
    public string ThumbnailUrl { get; set; }

    [Field("title", FieldType.String, false, true, sort: true)]
    public string Title { get; set; }
}
