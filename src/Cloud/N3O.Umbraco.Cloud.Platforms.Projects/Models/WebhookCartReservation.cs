using NodaTime;

namespace N3O.Umbraco.Cloud.Platforms.Projects.Models;

public class WebhookCartReservation {
    public WebhookCartReservation(WebhookCartItem cartItem, Instant reservedUntil) {
        CartItem = cartItem;
        ReservedUntil = reservedUntil;
    }

    public WebhookCartItem CartItem { get; }
    public Instant ReservedUntil { get; }
}
