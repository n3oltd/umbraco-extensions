using N3O.Umbraco.Data.Builders;
using N3O.Umbraco.Data.Lookups;
using N3O.Umbraco.Data.Models;
using N3O.Umbraco.Extensions;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using IParser = N3O.Umbraco.Data.Parsing.IParser;

namespace N3O.Umbraco.Data;

public class CsvReader : ICsvReader {
    private readonly IParser _parser;
    private readonly ITableBuilder _tableBuilder;
    private readonly IColumnRangeBuilder _columnRangeBuilder;
    private readonly bool _hasColumnHeadings;
    private readonly StreamReader _streamReader;
    private readonly CsvHelper.CsvReader _csv;
    private readonly IReadOnlyList<string> _columnHeadings;
    private readonly Dictionary<string, int> _columnIndexMap = new();
    private bool? _firstRowResult;
    private int _skippedRecords;

    public CsvReader(IParser parser,
                     ITableBuilder tableBuilder,
                     IColumnRangeBuilder columnRangeBuilder,
                     TextEncoding textEncoding,
                     Stream stream,
                     bool hasColumnHeadings,
                     string delimiter) {
        var encoding = Encoding.GetEncoding(textEncoding.CodePage);
        
        _parser = parser;
        _tableBuilder = tableBuilder;
        _columnRangeBuilder = columnRangeBuilder;
        _hasColumnHeadings = hasColumnHeadings;
        _streamReader = new StreamReader(stream, encoding, leaveOpen: true);

        _csv = CsvHelper.CsvReader.Create(_streamReader, GetOptions(delimiter));

        if (hasColumnHeadings) {
            if (!_csv.Read()) {
                _csv.Dispose();

                throw new Exception("No header record was found");
            }

            _columnHeadings = _csv.Current.ToArray().Select(x => x.HasValue() ? x.Trim() : null).ToList();
            ColumnCount = _columnHeadings.Count;
            ReadRow(true);
        } else {
            ReadRow(true);
            ColumnCount = Row.GetColumnCount();
        }
    }

    public int ColumnCount { get; }

    public IReadOnlyList<string> GetColumnHeadings() {
        if (!_hasColumnHeadings) {
            throw new Exception($"Cannot call {nameof(GetColumnHeadings)} when {nameof(_hasColumnHeadings)} is false");
        }

        return _columnHeadings;
    }

    public bool ReadRow() => ReadRow(false);
    
    public ITable ReadTable(string name) {
        var tableBuilderActions = GetTableBuilderActions();

        var tableBuilder = _tableBuilder.Untyped(name);

        while (ReadRow()) {
            foreach (var action in tableBuilderActions) {
                action(tableBuilder);
            }
            
            tableBuilder.NextRow();
        }

        var table = tableBuilder.Build();

        return table;
    }

    public void Skip(int rows) {
        for (var i = 0; i < rows; i++) {
            _csv.Read();
        }
    }

    public void Dispose() {
        _csv?.Dispose();
        _streamReader?.Dispose();
    }

    private int GetColumnIndex(string heading) {
        if (!_hasColumnHeadings) {
            throw new Exception($"Cannot retrieve columns by heading as {nameof(_hasColumnHeadings)} is false");
        }

        heading = heading.Trim();
        
        var result = _columnIndexMap.GetOrAdd(heading, () => {
            var index = _columnHeadings.IndexOf(x => string.Equals(x,
                                                                   heading,
                                                                   StringComparison.InvariantCultureIgnoreCase));

            return index;
        });

        return result;
    }

    public CsvRow Row { get; private set; }
    
    public event EventHandler<CsvErrorEventArgs> OnRowError;

    private bool ReadRow(bool firstRead) {
        bool result;
        
        if (_firstRowResult.HasValue()) {
            result = _firstRowResult.Value;
            
            _firstRowResult = null;
        } else {
            result = _csv.Read();

            if (result) {
                // RowNumber counts only the records Read returns, and the row a user is told about counts the ones
                // ShouldSkipRecord skipped as well
                Row = new CsvRow(_parser,
                                 (int) _csv.RowNumber + _skippedRecords,
                                 () => _csv.FieldCount,
                                 GetColumnIndex,
                                 index => {
                                     try {
                                         return (true, _csv.GetString(index));
                                     } catch {
                                         return (false, null);
                                     }
                                 });

                Row.OnError += RaiseError;
            } else {
                Row = null;
            }

            if (firstRead) {
                _firstRowResult = result;
            }
        }

        return result;
    }
    
    private IReadOnlyList<Action<IUntypedTableBuilder>> GetTableBuilderActions() {
        var tableBuilderActions = new List<Action<IUntypedTableBuilder>>();
        
        if (_hasColumnHeadings) {
            foreach (var columnHeading in GetColumnHeadings()) {
                var columnRange = _columnRangeBuilder.String<string>().Title(columnHeading).Build();
                
                tableBuilderActions.Add(b => b.AddValue(columnRange, Row.GetRawField(columnHeading)));
            }
        } else {
            for (var i = 0; i < ColumnCount; i++) {
                var columnNumber = i + 1;
                var columnRange = _columnRangeBuilder.String<string>().Title(columnNumber.ToString()).Build();
                
                tableBuilderActions.Add(b => b.AddValue(columnRange, Row.GetRawField(columnNumber)));
            }
        }

        return tableBuilderActions;
    }

    private void RaiseError(object sender, CsvErrorEventArgs e) {
        var handler = OnRowError;
        handler?.Invoke(this, e);
    }
    
    private CsvHelper.CsvReaderOptions GetOptions(string delimiter) {
        if (delimiter?.Length != 1) {
            throw new ArgumentException("The delimiter must be a single character", nameof(delimiter));
        }

        var shouldSkipRecord = new CsvHelper.CsvShouldSkipRecord(ShouldSkipRecord);

        // Only the records ShouldSkipRecord sees are skipped when empty and counted in the row numbers users are told,
        // so the header is read as a record and blank lines are not skipped before it sees them
        var options = CsvHelper.CsvReaderOptions.Default with {
            DetectSeparatorHint = false,
            HasHeader = false,
            MissingField = CsvHelper.CsvMissingFieldHandling.Throw,
            Separator = delimiter[0],
            ShouldSkipRecord = shouldSkipRecord,
            SkipEmptyLines = false,
            TrimInsideQuotes = true,
            TrimWhitespace = true,
            WhitespaceCharacters = " "
        };

        return options;
    }

    private bool ShouldSkipRecord(CsvHelper.CsvRow record) {
        var skip = record.ToArray().None(x => x.HasValue());

        if (skip) {
            _skippedRecords++;
        }

        return skip;
    }
}
