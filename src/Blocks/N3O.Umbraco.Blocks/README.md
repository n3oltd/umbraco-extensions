# N3O.Umbraco.Blocks

Turns Umbraco block lists into rendered HTML, giving each block's view a view model.
`IBlocksRenderer.RenderBlocksAsync` renders every block in a property. An `IBlockModule` adds data
to a block's view model, so a package can add to a block it doesn't own.

A block that offers variants has a partial for each, `Views/Partials/Blocks/<block
alias>/<variant>.cshtml`, beside a `default.cshtml`. `Html.RenderBlockVariantAsync` renders the
chosen one. A variant is named after its thumbnail, so `Alt1.png` renders `alt1.cshtml`.
