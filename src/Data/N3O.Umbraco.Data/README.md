# N3O.Umbraco.Data

Imports and exports Umbraco content as spreadsheets. An editor starts an export or an import from a
content app on the node itself, the work runs as a background job, and the result is a workbook in
Excel or CSV form.

A column is produced per property by an `IPropertyConverter`, which is chosen by the property
editor's alias, so a property editor this package has never heard of is exported and imported
correctly as soon as a package ships a converter for it. Filters let a package exclude content or
properties from either direction, and content matchers decide whether an imported row updates an
existing node or creates one.

Imported values are parsed rather than assigned. Each cell goes through a parser for its data type
and a failure is recorded against the row in an error log instead of aborting the import, so one bad
cell does not lose the rest of the file. Date patterns and the decimal separator are part of the
parse settings, because the same digits mean different dates and different numbers depending on
them, and a wrong setting produces a file that imports without error and with wrong values.

Values another system owns are kept outside content as external records, which that system sends
through a webhook. The External Value property editor shows a record's value on a node as read-only
text, and `IExternalValues` gives a site the value to use: the editor's override when there is one,
otherwise the record's. Link a node to its record by a key that editors can't change. When the
system gives something a new key, it sends the previous ones too, and the record keeps the key it
was first stored under, so the node still finds it. A record the system unpublishes keeps its
values, and `IExternalValues` tells a site whether a node's record is published, so the site can
stop offering what it describes.

It also carries the table and workbook builders the rest of the estate uses to produce spreadsheets,
where attributes on a row class declare the column title, order, formatting and alignment.
