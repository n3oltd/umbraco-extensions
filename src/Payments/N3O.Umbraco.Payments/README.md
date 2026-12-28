# N3O.Umbraco.Payments

The payment abstraction the provider packages implement. A payment method says whether its provider
can take a payment now, store a credential for later payments, or both, and which countries and
currencies it is offered in. A site turns a provider on by creating its settings content.

A payment keeps a history of what happened to it, such as being declined or needing 3D Secure.
`IPaymentsScope.DoAsync` runs a provider's operation on a payment and saves the result.
