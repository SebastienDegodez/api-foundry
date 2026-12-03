# Simulated GitHub

| File | What | Edited by hand |
|---|---|---|
| `api.github.com.2022-11-28.yaml` | GitHub's official OpenAPI description, API version 2022-11-28 (Microcks service `GitHub v3 REST API` 1.1.4) | No, kept as published |
| `github-metadata.yaml` | `APIMetadata`: the JS dispatchers of the operations Foundry calls | Yes |
| `github-examples.yaml` | `APIExamples`: the requests and answers of the simulated GitHub | Yes |

Source: <https://github.com/github/rest-api-description>, `descriptions/api.github.com/api.github.com.2022-11-28.yaml`
at commit `6d14f829a5e25c8b6952129874d5eb990de5563f`, git blob `e75b43fb6dc196ace717eaef00c01f207bb200f0`
(`.gitattributes` hides its diff). To check it is still as published:
`git rev-parse HEAD:foundry-app/src/test/resources/github/api.github.com.2022-11-28.yaml` gives that blob.

To update it, replace the file with a newer published one and keep the service version in
`GitHubSimulation.VERSION` in step with its `info.version`.

Microcks only matches a path parameter holding a `/` (`ref` = `heads/main`, `path` = `refunds/openapi.json`)
on a path an example declares exactly, so every such path Foundry calls has its own example.
