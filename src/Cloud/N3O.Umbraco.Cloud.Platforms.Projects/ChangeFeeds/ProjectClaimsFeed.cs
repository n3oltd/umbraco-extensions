using Microsoft.Extensions.Logging;
using N3O.Umbraco.Cloud.Platforms.Projects.Commands;
using N3O.Umbraco.Cloud.Platforms.Projects.Content;
using N3O.Umbraco.Cloud.Platforms.Projects.Entities;
using N3O.Umbraco.Cloud.Platforms.Projects.Models;
using N3O.Umbraco.Cloud.Platforms.Projects.NamedParameters;
using N3O.Umbraco.Constants;
using N3O.Umbraco.Content;
using N3O.Umbraco.Entities;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Scheduler;
using NodaTime;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using static N3O.Umbraco.Scheduler.Extensions.BackgroundJobExtensions;

namespace N3O.Umbraco.Cloud.Platforms.Projects.ChangeFeeds;

public class ProjectClaimsFeed : ChangeFeed<ProjectClaims> {
    private static readonly string ProjectAlias = AliasHelper<ProjectContent>.ContentTypeAlias();

    private readonly IBackgroundJob _backgroundJob;
    private readonly IClock _clock;
    private readonly IEnumerable<IContentDataChangedHandler> _contentDataChangedHandlers;
    private readonly IContentLocator _contentLocator;
    private readonly IProjectAvailability _projectAvailability;
    private readonly IProjectRecords _projectRecords;

    public ProjectClaimsFeed(ILogger<ProjectClaimsFeed> logger,
                             IBackgroundJob backgroundJob,
                             IClock clock,
                             IEnumerable<IContentDataChangedHandler> contentDataChangedHandlers,
                             IContentLocator contentLocator,
                             IProjectAvailability projectAvailability,
                             IProjectRecords projectRecords)
        : base(logger) {
        _backgroundJob = backgroundJob;
        _clock = clock;
        _contentDataChangedHandlers = contentDataChangedHandlers;
        _contentLocator = contentLocator;
        _projectAvailability = projectAvailability;
        _projectRecords = projectRecords;
    }

    protected override async Task ProcessChangeAsync(EntityChange<ProjectClaims> entityChange) {
        var sessionEntity = entityChange.SessionEntity;
        var databaseEntity = entityChange.DatabaseEntity;
        var projectClaims = sessionEntity ?? databaseEntity;

        foreach (var reservation in GetReservationsChanged(sessionEntity, databaseEntity)) {
            ScheduleExpiry(projectClaims, reservation);
        }

        var now = _clock.GetCurrentInstant();
        var projects = _contentLocator.AllInCulture(ProjectAlias, Cultures.All)
                                      .Where(x => x.As<ProjectContent>().Code == projectClaims.Code);

        foreach (var project in projects) {
            var projectRecord = await _projectRecords.GetAsync(project.As<ProjectContent>());
            var before = _projectAvailability.Get(projectRecord, databaseEntity, now);
            var after = _projectAvailability.Get(projectRecord, sessionEntity, now);

            if (before != after) {
                foreach (var contentDataChangedHandler in _contentDataChangedHandlers) {
                    await contentDataChangedHandler.HandleAsync(project);
                }
            }
        }
    }

    private IReadOnlyList<ProjectReservation> GetReservationsChanged(ProjectClaims sessionEntity,
                                                                     ProjectClaims databaseEntity) {
        var stored = databaseEntity.OrEmpty(x => x.Reservations).ToList();

        return sessionEntity.OrEmpty(x => x.Reservations)
                            .Where(x => stored.None(y => y.CartItemId == x.CartItemId &&
                                                         y.ReservedUntil == x.ReservedUntil))
                            .ToList();
    }

    private void ScheduleExpiry(ProjectClaims projectClaims, ProjectReservation reservation) {
        var id = projectClaims.Id;
        var jobName = GetJobName<ExpireProjectReservationCommand>(projectClaims.Code, reservation.CartItemId);
        var at = Instant.FromUnixTimeSeconds(reservation.ReservedUntil.ToUnixTimeSeconds() + 1);

        _backgroundJob.Schedule<ExpireProjectReservationCommand>(jobName, at, p => p.Add<ProjectClaimsId>(id));
    }
}
