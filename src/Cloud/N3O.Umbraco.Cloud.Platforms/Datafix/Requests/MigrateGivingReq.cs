using System;

namespace N3O.Umbraco.Cloud.Platforms.Models;

public class MigrateGivingReq {
    public int? Limit { get; set; }
    public bool IncludeCrossSells { get; set; } = true;

    public Guid? DefaultIconMediaId { get; set; }
    public Guid? DefaultImageMediaId { get; set; }
    public Guid? DefaultHeroImageMediaId { get; set; }

    public bool AllowPlaceholderMedia { get; set; }
}
