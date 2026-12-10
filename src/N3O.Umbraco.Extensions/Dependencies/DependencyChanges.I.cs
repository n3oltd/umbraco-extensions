namespace N3O.Umbraco.Dependencies;

public interface IDependencyChanges {
    void Raise(DependencyReference reference, bool referenceHandled = false);
}
