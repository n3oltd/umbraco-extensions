using HandlebarsDotNet;
using HandlebarsDotNet.IO;
using N3O.Umbraco.Templates.Models;
using System;
using IHandlebarsFormatter = HandlebarsDotNet.IO.IFormatter;

namespace N3O.Umbraco.Templates.Handlebars;

public class PlainTextFormatter : IHandlebarsFormatter, IFormatterProvider {
    public void Format<T>(T value, in EncodedTextWriter writer) {
        writer.Write((value as PlainText)?.ToHtml(), encode: false);
    }

    public bool TryCreateFormatter(Type type, out IHandlebarsFormatter formatter) {
        formatter = type == typeof(PlainText) ? this : null;

        return formatter != null;
    }
}
