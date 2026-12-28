# N3O.Umbraco.Giving.Checkout

Takes a cart through to a completed gift. The checkout records the supporter's account details,
consent, tax status, regular giving options and payments.

A checkout goes through stages. Each says whether this checkout needs it, whether it is complete and
which page shows it, so a supporter is only sent to the pages their gift needs. A single donation
and a regular gift are separate stages, and completing either sends its receipt and its webhook and
clears its part of the cart. Receipt templates are Umbraco content.

A dev tools endpoint resends a checkout's webhook, for a gift that didn't arrive downstream.
