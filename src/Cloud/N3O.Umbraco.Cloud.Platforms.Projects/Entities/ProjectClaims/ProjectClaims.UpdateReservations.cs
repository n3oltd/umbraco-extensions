using N3O.Umbraco.Cloud.Platforms.Projects.Models;
using System.Collections.Generic;
using System.Linq;

namespace N3O.Umbraco.Cloud.Platforms.Projects.Entities;

public partial class ProjectClaims {
    public void UpdateReservations(IEnumerable<ProjectReservation> reservations) {
        var updated = Reservations.ToList();

        foreach (var reservation in reservations) {
            var stored = updated.SingleOrDefault(x => x.CartItemId == reservation.CartItemId);

            if (stored == null) {
                updated.Add(reservation);
            } else if (reservation.ReservedUntil > stored.ReservedUntil) {
                updated[updated.IndexOf(stored)] = reservation;
            }
        }

        Reservations = updated;
    }
}
