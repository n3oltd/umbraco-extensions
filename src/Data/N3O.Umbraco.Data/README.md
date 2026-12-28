# N3O.Umbraco.Data

Imports Umbraco content from CSV and exports it to Excel or CSV. An editor starts either from the
content itself, and it runs in the background. A value that can't be read is reported against its
row and the rest of the file is still imported. Check the date pattern and decimal separator first,
because a wrong one imports wrong values without an error.

A package adds support for a property editor by shipping an `IPropertyConverter` for it. The
builders behind the spreadsheets can be used by other packages too.

Values another system owns are kept as external records, which that system sends through a webhook.
The External Value property editor shows a record's value on a node. `IExternalValues` gives a site
the value to use, which is the editor's override when there is one, and says whether the record is
still published. Link a node to its record by a key that editors can't change. A system that changes
a key sends the old ones as `previousKeys`.
