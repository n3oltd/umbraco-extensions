using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Search.Typesense.Models;
using System;
using System.Globalization;
using Typesense.Setup;

namespace N3O.Umbraco.Search.Typesense;

public class TypesenseOptions : IConfigureNamedOptions<Config> {
    public static readonly string InternalName = "Internal";

    private readonly IConfiguration _configuration;

    public TypesenseOptions(IConfiguration configuration) {
        _configuration = configuration;
    }
    
    public void Configure(Config options) {
        Configure(Options.DefaultName, options);
    }

    public void Configure(string name, Config options) {
        var typesenseSettings = GetTypesenseSettings();

        if (typesenseSettings.ApiKey.HasValue() && typesenseSettings.Node.HasValue() && typesenseSettings.Port.HasValue()) {
            options.ApiKey = typesenseSettings.ApiKey;
            options.SearchApiKey = typesenseSettings.SearchApiKey;
            options.Nodes = [GetNode(name, typesenseSettings)];
        }
    }

    private Node GetNode(string name, TypesenseSettings typesenseSettings) {
        if (name == InternalName && typesenseSettings.InternalUrl.HasValue()) {
            var url = new Uri(typesenseSettings.InternalUrl);

            return new Node(url.Host, url.Port.ToString(CultureInfo.InvariantCulture), url.Scheme);
        } else {
            return new Node(typesenseSettings.Node,
                            typesenseSettings.Port.ToString(CultureInfo.InvariantCulture),
                            "https");
        }
    }
    
    private TypesenseSettings GetTypesenseSettings() {
        var typesenseSettings = new TypesenseSettings();
        
        _configuration.GetSection(TypesenseConstants.Configuration.Section).Bind(typesenseSettings);

        return typesenseSettings;
    }
}