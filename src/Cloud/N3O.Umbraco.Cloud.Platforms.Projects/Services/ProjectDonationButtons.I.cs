using N3O.Umbraco.Cloud.Platforms.Models;
using N3O.Umbraco.Cloud.Platforms.Projects.Content;
using System.Threading;
using System.Threading.Tasks;

namespace N3O.Umbraco.Cloud.Platforms.Projects;

public interface IProjectDonationButtons {
    Task<DonationButton> GetAsync(ProjectContent project, CancellationToken cancellationToken = default);
}
