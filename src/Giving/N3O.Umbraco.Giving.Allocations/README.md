# N3O.Umbraco.Giving.Allocations

Models what a gift is for. An allocation is one of four types, fund, sponsorship, feedback or
Qurbani, and carries the fund dimensions, scheme and options its type needs, so the other giving
packages handle a mixed basket in one way.

Editors define the giving offer in Umbraco: donation forms, the options for each type with their
price handles, and upsell offers. Donation items, schemes and fund dimensions come from the cloud
with their prices and pricing rules, and the amount a supporter enters is checked against them.

A package can add fields of its own to an allocation through its request binder and validator.
