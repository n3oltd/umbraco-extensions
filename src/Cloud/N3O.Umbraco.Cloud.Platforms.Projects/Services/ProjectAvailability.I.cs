using N3O.Umbraco.Cloud.Platforms.Projects.Entities;
using N3O.Umbraco.Cloud.Platforms.Projects.Lookups;
using N3O.Umbraco.Cloud.Platforms.Projects.Models;
using NodaTime;

namespace N3O.Umbraco.Cloud.Platforms.Projects;

public interface IProjectAvailability {
    AvailabilityStatus Get(ProjectRecord projectRecord, ProjectClaims projectClaims, Instant at);
    int? GetPlacesLeft(ProjectRecord projectRecord, ProjectClaims projectClaims, Instant at);
}
