using N3O.Umbraco.Cloud.Platforms.Projects.Content;
using N3O.Umbraco.Cloud.Platforms.Projects.Models;
using System.Threading;
using System.Threading.Tasks;

namespace N3O.Umbraco.Cloud.Platforms.Projects;

public interface IProjectRecords {
    Task<ProjectRecord> GetAsync(ProjectContent project, CancellationToken cancellationToken = default);
    Task<bool> IsPublishedAsync(ProjectContent project, CancellationToken cancellationToken = default);
}
