using Microsoft.Extensions.DependencyInjection;
using N3O.Umbraco.Composing;
using N3O.Umbraco.Extensions;
using Umbraco.Cms.Core.DependencyInjection;

namespace N3O.Umbraco.Dependencies;

public class DependenciesComposer : Composer {
    public override void Compose(IUmbracoBuilder builder) {
        RegisterAll(t => t.ImplementsInterface<IDependentFinder>(),
                    t => builder.Services.AddTransient(typeof(IDependentFinder), t));

        RegisterAll(t => t.ImplementsInterface<IDependentHandler>(),
                    t => builder.Services.AddTransient(typeof(IDependentHandler), t));
    }
}
