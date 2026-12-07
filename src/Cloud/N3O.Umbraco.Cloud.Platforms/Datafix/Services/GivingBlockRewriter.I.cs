using N3O.Umbraco.Cloud.Platforms.Models;
using System;
using System.Collections.Generic;

namespace N3O.Umbraco.Cloud.Platforms;

public interface IGivingBlockRewriter {
    IReadOnlyList<GivingMigrationIssueRes> FindReferences(IReadOnlyCollection<Guid> legacyIds);
    GivingMigrationRepointRes Repoint(RepointGivingBlocksReq req);
    GivingMigrationRewriteRes Rewrite(RewriteGivingBlocksReq req);
}
