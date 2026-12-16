using N3O.Umbraco.Content;
using N3O.Umbraco.Events.Content;

namespace N3O.Umbraco.Events.Lookups;

public class EventsSpecialPages : ISpecialContents {
    public static readonly SpecialContent Events = new(AliasHelper<EventsPageContent>.ContentTypeAlias(),
                                                       "Events Page",
                                                       "eventsPage",
                                                       AliasHelper<EventContent>.ContentTypeAlias());
}
