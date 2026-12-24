using HandlebarsDotNet;
using Microsoft.Extensions.Logging;
using N3O.Umbraco.Json;
using N3O.Umbraco.Templates.Models;
using System.Linq;

namespace N3O.Umbraco.Templates.Handlebars.Helpers;

public abstract class Helper : HelperBase, IHelper {
    protected Helper(ILogger logger, IJsonProvider jsonProvider, int args) : base(logger, jsonProvider, args) { }

    protected Helper(ILogger logger, IJsonProvider jsonProvider, int minArgs, int maxArgs) :
        base(logger, jsonProvider, minArgs, maxArgs) { }

    public abstract string Name { get; }

    public void Execute(EncodedTextWriter writer, HandlebarsDotNet.Context context, Arguments args) {
        var suppressEncoding = writer.SuppressEncoding;

        // Plain text is always written encoded
        if (args.Any(x => x is PlainText)) {
            writer.SuppressEncoding = false;
        }

        Try(args, x => Execute(writer, context, x));

        writer.SuppressEncoding = suppressEncoding;
    }

    protected abstract void Execute(EncodedTextWriter writer, HandlebarsDotNet.Context context, HandlebarsArguments args);
}
