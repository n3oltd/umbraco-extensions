using N3O.Umbraco.Cloud.Platforms.Projects.Models;
using N3O.Umbraco.Constants;
using N3O.Umbraco.Entities;
using System.Collections.Generic;
using Umbraco.Extensions;

namespace N3O.Umbraco.Cloud.Platforms.Projects.Entities;

public partial class ProjectClaims : Entity {
    public string Code { get; private set; }
    public IReadOnlyList<ProjectGift> Gifts { get; private set; } = [];
    public IReadOnlyList<ProjectReservation> Reservations { get; private set; } = [];

    public static EntityId GetId(string code) {
        return string.Join(StringSeparators.Data, nameof(ProjectClaims), code).ToGuid();
    }
}
