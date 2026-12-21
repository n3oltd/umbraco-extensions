using N3O.Umbraco.Cloud.Platforms.Projects.Criteria;
using N3O.Umbraco.Cloud.Platforms.Projects.Models;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace N3O.Umbraco.Cloud.Platforms.Projects;

public interface IProjectsFinder {
    Task<IReadOnlyList<ProjectDocument>> FindProjectsAsync(ProjectCriteria criteria = null,
                                                           CancellationToken cancellationToken = default);
}
