using N3O.Umbraco.Blog.Content;
using N3O.Umbraco.Content;

namespace N3O.Umbraco.Blog.Lookups;

public class BlogSpecialPages : ISpecialContents {
    public static readonly SpecialContent Blog = new(AliasHelper<BlogPageContent>.ContentTypeAlias(),
                                                     "Blog Page",
                                                     "blogPage",
                                                     AliasHelper<BlogPostContent>.ContentTypeAlias());
}
