using HandlebarsDotNet;
using N3O.Umbraco.Json;
using N3O.Umbraco.Templates.Models;

namespace N3O.Umbraco.Templates.Handlebars;

public class HandlebarsArguments {
    private readonly IJsonProvider _jsonProvider;
    private readonly Arguments _arguments;

    public HandlebarsArguments(IJsonProvider jsonProvider, Arguments arguments) {
        _jsonProvider = jsonProvider;
        _arguments = arguments;
    }

    public int Count => _arguments.Length;

    public TValue Get<TValue>(int index) {
        var argument = _arguments[index] is PlainText plainText ? plainText.Text : _arguments[index];

        if (argument == default) {
            return default;
        }
    
        if (argument is TValue value) {
            return value;
        }

        var json = _jsonProvider.SerializeObject(argument);

        return _jsonProvider.DeserializeObject<TValue>(json);
    }
    
    public string GetJson( int index) {
        var arg = Get<object>(index);

        if (arg == null) {
            return null;
        } else {
            return _jsonProvider.SerializeObject(arg);
        }
    }

    public bool TryGet<TValue>(int index, out TValue value) {
        try {
            value = Get<TValue>(index);
        
            return true;
        } catch {
            value = default;
        
            return false;
        }
    }
}
