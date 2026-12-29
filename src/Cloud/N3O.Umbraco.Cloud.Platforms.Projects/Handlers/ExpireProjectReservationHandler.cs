using N3O.Umbraco.Cloud.Platforms.Projects.Commands;
using N3O.Umbraco.Cloud.Platforms.Projects.Content;
using N3O.Umbraco.Cloud.Platforms.Projects.Entities;
using N3O.Umbraco.Constants;
using N3O.Umbraco.Content;
using N3O.Umbraco.Entities;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Mediator;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace N3O.Umbraco.Cloud.Platforms.Projects.Handlers;

public class ExpireProjectReservationHandler : IRequestHandler<ExpireProjectReservationCommand, None, None> {
    private static readonly string ProjectAlias = AliasHelper<ProjectContent>.ContentTypeAlias();

    private readonly IEnumerable<IContentDataChangedHandler> _contentDataChangedHandlers;
    private readonly IContentLocator _contentLocator;
    private readonly IRepository<ProjectClaims> _repository;

    public ExpireProjectReservationHandler(IEnumerable<IContentDataChangedHandler> contentDataChangedHandlers,
                                           IContentLocator contentLocator,
                                           IRepository<ProjectClaims> repository) {
        _contentDataChangedHandlers = contentDataChangedHandlers;
        _contentLocator = contentLocator;
        _repository = repository;
    }

    public async Task<None> Handle(ExpireProjectReservationCommand req, CancellationToken cancellationToken) {
        var projectClaims = await req.ProjectClaimsId.RunAsync(_repository.GetAsync, true, cancellationToken);
        var projects = _contentLocator.AllInCulture(ProjectAlias, Cultures.All)
                                      .Where(x => x.As<ProjectContent>().Code == projectClaims.Code);

        foreach (var project in projects) {
            foreach (var contentDataChangedHandler in _contentDataChangedHandlers) {
                await contentDataChangedHandler.HandleAsync(project, cancellationToken);
            }
        }

        return None.Empty;
    }
}
