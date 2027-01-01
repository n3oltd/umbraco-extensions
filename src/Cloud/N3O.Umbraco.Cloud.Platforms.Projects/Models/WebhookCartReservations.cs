using System.Collections.Generic;

namespace N3O.Umbraco.Cloud.Platforms.Projects.Models;

public class WebhookCartReservations {
    public WebhookCartReservations(IEnumerable<WebhookCartReservation> reservations) {
        Reservations = reservations;
    }

    public IEnumerable<WebhookCartReservation> Reservations { get; }
}
