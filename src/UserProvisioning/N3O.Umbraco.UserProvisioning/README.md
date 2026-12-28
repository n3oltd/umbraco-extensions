# N3O.Umbraco.UserProvisioning

Creates, updates and deactivates Umbraco back office users from an identity provider over SCIM 2.0,
so administrators only manage directory groups. A user who is removed is deactivated rather than
deleted, which keeps their content history.

```json
{
  "N3O": {
    "UserProvisioning": {
      "Enabled": true,
      "BaseRoute": "/umbraco/scim",
      "BearerToken": "<from the secret store>",
      "GovernedDomains": "example.org;example.com",
      "AdministratorGroups": "CMS Administrators",
      "EditorGroups": "CMS Editors;CMS Contributors",
      "LogRequests": false
    }
  }
}
```

`AdministratorGroups` and `EditorGroups` name the directory groups that fill each role, separated by
semicolons. A group named in both stops the site starting. `GovernedDomains` lists the email domains
the identity provider owns, and users with any other address are left alone. `LogRequests` is off by
default because requests carry names and email addresses.