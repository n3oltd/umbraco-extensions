using N3O.Umbraco.Cloud.Platforms.Projects.Entities;
using N3O.Umbraco.Cloud.Platforms.Projects.Lookups;
using N3O.Umbraco.Cloud.Platforms.Projects.Models;
using N3O.Umbraco.Extensions;
using NodaTime;
using System.Linq;

namespace N3O.Umbraco.Cloud.Platforms.Projects;

public class ProjectAvailability : IProjectAvailability {
    public AvailabilityStatus Get(ProjectRecord projectRecord, ProjectClaims projectClaims, Instant at) {
        var projectSchemes = projectRecord.OrEmpty(x => x.Schemes).ToList();

        if (!projectSchemes.IsSingle()) {
            return null;
        }

        var projectScheme = projectSchemes.Single();

        if (!projectScheme.Capacity.HasValue) {
            return AvailabilityStatuses.Available;
        }

        var gifts = projectClaims.OrEmpty(x => x.Gifts).ToList();
        var giftCartItemIds = gifts.SelectMany(x => x.CartItemIds).ToList();
        var giftsCounted = gifts.Count(x => IsCounted(x, projectScheme));
        var reservationsCounted = projectClaims.OrEmpty(x => x.Reservations)
                                               .Count(x => at < x.ReservedUntil &&
                                                           !giftCartItemIds.Contains(x.CartItemId));
        var unplaced = projectScheme.Capacity.Value - giftsCounted;
        var available = unplaced - reservationsCounted;

        return GetStatus(available, unplaced);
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

    private bool IsCounted(ProjectGift gift, ProjectRecordScheme projectScheme) {
        return !gift.IsCancelled &&
               !projectScheme.Placed.Contains(gift.Reference) &&
               (!projectScheme.ProjectSchemeId.HasValue ||
                gift.ProjectId == null ||
                gift.ProjectId == projectScheme.ProjectSchemeId);
    }
}
