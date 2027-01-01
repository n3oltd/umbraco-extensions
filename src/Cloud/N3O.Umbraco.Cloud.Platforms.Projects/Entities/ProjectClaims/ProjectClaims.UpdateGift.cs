using N3O.Umbraco.Cloud.Platforms.Projects.Models;
using System.Linq;

namespace N3O.Umbraco.Cloud.Platforms.Projects.Entities;

public partial class ProjectClaims {
    public void UpdateGift(ProjectGift gift) {
        var updated = Gifts.ToList();
        var stored = updated.SingleOrDefault(x => x.Reference == gift.Reference);

        if (stored == null) {
            updated.Add(gift);
        } else if (Replaces(gift, stored)) {
            updated[updated.IndexOf(stored)] = gift;
        }

        Gifts = updated;
    }

    private bool Replaces(ProjectGift gift, ProjectGift stored) {
        return gift.UpdatedAt > stored.UpdatedAt || (gift.UpdatedAt == stored.UpdatedAt && !stored.IsCancelled);
    }
}
