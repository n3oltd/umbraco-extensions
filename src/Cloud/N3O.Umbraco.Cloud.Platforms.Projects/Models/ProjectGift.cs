using N3O.Umbraco.Extensions;
using NodaTime;
using System;
using System.Collections.Generic;
using System.Linq;

namespace N3O.Umbraco.Cloud.Platforms.Projects.Models;

public class ProjectGift : Value {
    public ProjectGift(long reference,
                       Guid? projectId,
                       bool isCancelled,
                       IEnumerable<Guid> cartItemIds,
                       Instant updatedAt) {
        Reference = reference;
        ProjectId = projectId;
        IsCancelled = isCancelled;
        CartItemIds = cartItemIds.OrEmpty().ToList();
        UpdatedAt = updatedAt;
    }

    public long Reference { get; }
    public Guid? ProjectId { get; }
    public bool IsCancelled { get; }
    public IReadOnlyList<Guid> CartItemIds { get; }
    public Instant UpdatedAt { get; }
}
