# N3O.Umbraco.AI

Brings in Umbraco AI with its prompts and the back office copilot, at versions known to work
together. Install it in the web project with at least one provider package:
`N3O.Umbraco.AI.Anthropic`, `N3O.Umbraco.AI.Google`, `N3O.Umbraco.AI.MicrosoftFoundry` or
`N3O.Umbraco.AI.OpenAI`.

Connections come from configuration rather than the back office. Each provider package declares one,
and its README lists the keys it reads: API keys under `Umbraco:AI:Secrets` and other settings under
`Umbraco:AI:Variables`. When the site starts, a connection is created if its keys are present and
removed if they are not, unless a profile uses it. Profiles, prompts and agents are set up in the
back office.

When Anthropic, Google or OpenAI refuses a request because the account has reached its limit, the
editor sees a message that says so and who to contact. `N3O.Umbraco.AI.LiteLLM` adds the same for a
gateway's allowance.
