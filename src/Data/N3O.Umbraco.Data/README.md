# N3O.Umbraco.Data

Imports and exports Umbraco content as spreadsheets, in Excel or CSV. An editor starts either from
the content itself, and it runs in the background. A value that can't be read is reported against
its row and the rest of the file is still imported. Check the date pattern and decimal separator
first, because a wrong one imports wrong values without an error.

A package adds support for a property editor by shipping an `IPropertyConverter` for it. The
builders behind the spreadsheets can be used by other packages too.

Values another system owns are kept as external records, which that system sends through a webhook.
The External Value property editor shows a record's value on a node, and `IExternalValues` gives a
site the value to use: the editor's override when there is one, otherwise the record's. Link a node
to its record by a key that editors can't change.
