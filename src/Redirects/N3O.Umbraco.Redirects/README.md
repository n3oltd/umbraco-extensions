# N3O.Umbraco.Redirects

Serves redirects declared in code and redirects editors create in the back office, each to a content
item or an external URL, and either permanent or temporary.

An editor names a redirect with the path it matches, and it takes effect shortly after it is
published. Paths match whatever their case, and with or without slashes at either end. Where two
redirects have the same path, the last one added wins. The query string of a request is passed on,
except for parameters the target sets itself.
