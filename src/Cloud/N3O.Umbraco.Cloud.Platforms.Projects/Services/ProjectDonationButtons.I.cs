using N3O.Umbraco.Cloud.Platforms.Projects.Content;
using N3O.Umbraco.Cloud.Platforms.Projects.Models;
using System.Threading;
using System.Threading.Tasks;

namespace N3O.Umbraco.Cloud.Platforms.Projects;

public interface IProjectDonationButtons {
    Task<ProjectDonationButtonResult> GetAsync(ProjectContent project, CancellationToken cancellationToken = default);
}
