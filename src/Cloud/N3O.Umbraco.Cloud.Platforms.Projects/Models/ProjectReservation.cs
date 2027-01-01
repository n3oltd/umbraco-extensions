using NodaTime;
using System;

namespace N3O.Umbraco.Cloud.Platforms.Projects.Models;

public class ProjectReservation : Value {
    public ProjectReservation(Guid cartItemId, Instant reservedUntil) {
        CartItemId = cartItemId;
        ReservedUntil = reservedUntil;
    }

    public Guid CartItemId { get; }
    public Instant ReservedUntil { get; }
}
