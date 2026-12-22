using N3O.Umbraco.Content;
using N3O.Umbraco.Extensions;
using System.Collections.Generic;
using System.Linq;
using Umbraco.Community.Contentment.DataEditors;

namespace N3O.Umbraco.Search.Typesense.Content;

public class SearchTagsContent : UmbracoContent<SearchTagsContent> {
    public IEnumerable<DataListItem> SearchableTags =>
        GetValue(x => x.SearchableTags).OrEmpty().Where(x => x.Name.HasValue());
}
