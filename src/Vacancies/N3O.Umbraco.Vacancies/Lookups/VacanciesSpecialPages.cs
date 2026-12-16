using N3O.Umbraco.Content;
using N3O.Umbraco.Vacancies.Content;

namespace N3O.Umbraco.Vacancies.Lookups;

public class VacanciesSpecialPages : ISpecialContents {
    public static readonly SpecialContent Vacancies = new(AliasHelper<VacanciesPageContent>.ContentTypeAlias(),
                                                          "Vacancies Page",
                                                          "vacanciesPage",
                                                          AliasHelper<VacancyContent>.ContentTypeAlias());
}
