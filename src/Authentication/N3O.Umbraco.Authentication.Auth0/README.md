# N3O.Umbraco.Authentication.Auth0

Signs Umbraco members and back office users in with Auth0. Each has a section of its own with the
same settings, so the two can use different tenants or connections.

```json
{
  "Authentication": {
    "Members": {
      "Auth0": {
        "Login": {
          "Authority": "https://<tenant>.eu.auth0.com",
          "ClientId": "<client id>",
          "ClientSecret": "<from the secret store>",
          "Domain": "<tenant>.eu.auth0.com",
          "ConnectionName": "Username-Password-Authentication",
          "AutoCreateDirectoryUser": true,
          "Passwordless": false
        },
        "Management": { "ApiIdentifier": "https://<tenant>.eu.auth0.com/api/v2/" },
        "M2M": { "ApiIdentifier": "<api identifier>" }
      }
    },
    "BackOffice": {
      "Auth0": { },
      "AutoRedirect": true
    }
  }
}
```

`Login` signs people in, `Management` reads and writes the user directory, and `M2M` gets tokens for
calling our own APIs. Each is a separate Auth0 application. With `AutoCreateDirectoryUser`, someone
added in Umbraco gets an Auth0 user when they are saved, and with `Passwordless` that user has no
password and signs in through a passwordless connection.

`AutoRedirect` sends the back office login straight to Auth0 and is on by default. Set it to `false`
in development to keep the login screen.
