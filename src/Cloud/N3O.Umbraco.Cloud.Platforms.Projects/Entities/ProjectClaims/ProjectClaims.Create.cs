namespace N3O.Umbraco.Cloud.Platforms.Projects.Entities;

public partial class ProjectClaims {
    public static ProjectClaims Create(string code) {
        var projectClaims = Create<ProjectClaims>(GetId(code));

        projectClaims.Code = code;

        return projectClaims;
    }
}
