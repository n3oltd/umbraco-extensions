using CsvHelper;
using N3O.Umbraco.Data.Lookups;
using N3O.Umbraco.Data.Models;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Localization;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace N3O.Umbraco.Data;

public class CsvWorkbook : ICsvWorkbook {
    private const string NewLine = "\r\n";

    private ITable _table;
    private bool _headers = true;
    private bool _writingHeaders;
    private TextEncoding _encoding = TextEncodings.Utf8;

    public void AddTable(ITable table) {
        _table = table;
    }

    public void Encoding(TextEncoding encoding) {
        _encoding = encoding;
    }

    public void Headers(bool enabled) {
        _headers = enabled;
    }

    public async Task SaveAsync(Stream stream, CancellationToken cancellationToken = default) {
        var textEncoding = System.Text.Encoding.GetEncoding(_encoding.CodePage);

        await using (var memoryStream = new MemoryStream()) {
            await using (var writer = new StreamWriter(memoryStream, textEncoding)) {
                var options = GetCsvWriterOptions();

                await using (var csv = CsvWriter.Create(writer, options)) {
                    if (_headers) {
                        await WriteHeadersAsync(csv, writer, _table.Columns);
                    }

                    await WriteBodyAsync(csv, writer, _table.Columns);
                }
            }

            var bytes = memoryStream.ToArray();

            stream.Write(textEncoding.GetPreamble());
            stream.Write(bytes);
        }
    }

    public async Task WriteTemplateAsync(IEnumerable<Column> columns,
                                         Stream stream,
                                         CancellationToken cancellationToken = default) {
        var textEncoding = System.Text.Encoding.GetEncoding(_encoding.CodePage);

        await using (var memoryStream = new MemoryStream()) {
            await using (var writer = new StreamWriter(memoryStream, textEncoding)) {
                var options = GetCsvWriterOptions();

                await using (var csv = CsvWriter.Create(writer, options)) {
                    await WriteHeadersAsync(csv, writer, columns);
                }
            }

            var bytes = memoryStream.ToArray();

            stream.Write(textEncoding.GetPreamble());
            stream.Write(bytes);
        }
    }

    private CsvWriterOptions GetCsvWriterOptions() {
        var shouldQuote = new CsvShouldQuote(ShouldQuote);
        var options = CsvWriterOptions.Default with {
            NewLine = NewLine,
            ShouldQuote = shouldQuote,
            ValidateFieldCount = false
        };

        return options;
    }

    private async Task WriteHeadersAsync(CsvWriter csv, TextWriter writer, IEnumerable<Column> columns) {
        var fields = columns.Select(x => x.Title?.Trim()).ToList();

        _writingHeaders = true;

        try {
            await WriteRecordAsync(csv, writer, fields);
        } finally {
            _writingHeaders = false;
        }
    }

    private async Task WriteBodyAsync(CsvWriter csv, TextWriter writer, IEnumerable<Column> columns) {
        for (var row = 0; row < _table.RowCount; row++) {
            var fields = columns.Select(x => GetCsvText(x.Formatter, _table[x, row])).ToList();

            await WriteRecordAsync(csv, writer, fields);
        }
    }

    private async Task WriteRecordAsync(CsvWriter csv, TextWriter writer, IReadOnlyList<string> fields) {
        if (fields.Count > 1 || fields.Any(x => x.HasValue())) {
            foreach (var field in fields) {
                csv.WriteField(field);
            }

            await csv.EndRecordAsync();
        } else {
            // CsvWriter refuses a record with no fields and quotes a lone empty one, and this export writes either
            // as an empty line
            await csv.FlushAsync();
            await writer.WriteAsync(NewLine);
        }
    }

    private bool ShouldQuote(ReadOnlySpan<char> field, Type fieldType, int fieldIndex, long recordIndex) {
        return _writingHeaders && Regex.IsMatch(field,
                                                @"[\s\n,]",
                                                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    private string GetCsvText(IFormatter formatter, Cell cell) {
        var csvValue = "";

        if (cell.HasValue(x => x.Value)) {
            if (cell.Type.IsAnyOf(Lookups.DataTypes.Date,
                                  Lookups.DataTypes.DateTime,
                                  Lookups.DataTypes.Decimal,
                                  Lookups.DataTypes.Integer,
                                  Lookups.DataTypes.Time)) {
                csvValue = cell.Type.ToInvariantText(cell.Value);
            } else {
                csvValue = cell.Type.ToText(formatter, cell.Value);
            }
        }

        return csvValue;
    }
}
