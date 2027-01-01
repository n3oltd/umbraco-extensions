using N3O.Umbraco.Cloud.Platforms.Projects.Entities;
using N3O.Umbraco.Cloud.Platforms.Projects.Lookups;
using N3O.Umbraco.Cloud.Platforms.Projects.Models;
using N3O.Umbraco.Extensions;
using NodaTime;
using System;
using System.Linq;

namespace N3O.Umbraco.Cloud.Platforms.Projects;

public class ProjectAvailability : IProjectAvailability {
    public AvailabilityStatus Get(ProjectRecord projectRecord, ProjectClaims projectClaims, Instant at) {
        var projectScheme = GetProjectScheme(projectRecord);

        if (projectScheme == null) {
            return null;
        }

        if (!projectScheme.Capacity.HasValue) {
            return AvailabilityStatuses.Available;
        }

        var unplaced = GetUnplaced(projectScheme, projectClaims);
        var available = GetPlacesLeft(unplaced, projectClaims, at);

        return GetStatus(available, unplaced);
    }

    public int? GetPlacesLeft(ProjectRecord projectRecord, ProjectClaims projectClaims, Instant at) {
        var projectScheme = GetProjectScheme(projectRecord);

        if (projectScheme?.Capacity == null) {
            return null;
        }

        var unplaced = GetUnplaced(projectScheme, projectClaims);

        return Math.Max(0, GetPlacesLeft(unplaced, projectClaims, at));
    }

    private int GetPlacesLeft(int unplaced, ProjectClaims projectClaims, Instant at) {
        var giftCartItemIds = projectClaims.OrEmpty(x => x.Gifts).SelectMany(x => x.CartItemIds).ToList();
        var reservationsCounted = projectClaims.OrEmpty(x => x.Reservations)
                                               .Count(x => at < x.ReservedUntil &&
                                                           !giftCartItemIds.Contains(x.CartItemId));

        return unplaced - reservationsCounted;
    }

    private ProjectRecordScheme GetProjectScheme(ProjectRecord projectRecord) {
        var projectSchemes = projectRecord.OrEmpty(x => x.Schemes).ToList();

        return projectSchemes.IsSingle() ? projectSchemes.Single() : null;
    }

    private AvailabilityStatus GetStatus(int available, int unplaced) {
        if (available > 0) {
            return AvailabilityStatuses.Available;
        } else if (unplaced > 0) {
            return AvailabilityStatuses.BeingFunded;
        } else {
            return AvailabilityStatuses.Funded;
        }
    }

    private int GetUnplaced(ProjectRecordScheme projectScheme, ProjectClaims projectClaims) {
        var giftsCounted = projectClaims.OrEmpty(x => x.Gifts).Count(x => IsCounted(x, projectScheme));

        return projectScheme.Capacity.Value - giftsCounted;
    }

    private bool IsCounted(ProjectGift gift, ProjectRecordScheme projectScheme) {
        return !gift.IsCancelled &&
               !projectScheme.Placed.Contains(gift.Reference) &&
               (!projectScheme.ProjectSchemeId.HasValue ||
                gift.ProjectId == null ||
                gift.ProjectId == projectScheme.ProjectSchemeId);
    }
}
