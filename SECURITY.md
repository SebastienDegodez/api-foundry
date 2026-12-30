# Security policy

## Report a vulnerability

Report it privately: [open a private report](https://github.com/SebastienDegodez/api-foundry/security/advisories/new).
Never use a public issue, discussion or pull request for it.

Tell us, if you can:

- what an attacker obtains, and what rights they need first;
- the steps to reproduce it, with the version or the commit;
- the settings that matter (identity provider, proxy, partners, agents).

Remove every real token, password and personal data from the report.

You can write in English or in French. We answer in the report itself, tell you whether we confirm it, and publish the fix
with an advisory. You are credited there unless you ask not to be.

## Supported versions

API Foundry has no stable version yet. Only the latest pre-release and the `main` branch receive security fixes.

## What is in scope

- The server, the command line, the web page, the Helm chart and the image of API Foundry MCP in this repository.
- Especially: reading or changing what belongs to another team, an agent or a token that gets more than its person gave it,
  a partner who sees what was not opened to them, and a secret that leaves in an example, a log or a pull request.

A vulnerability of Microcks, Kiota or another dependency goes to its own project. Tell us too when API Foundry makes it
worse.
