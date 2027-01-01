# Event model

One folder per feature, named after what the feature does (never after a story or issue number). Each folder's `README.md` holds the feature's slices: for each slice its trigger (Command or Query), state change (Domain Event), outcome (Read Model), rules, refusals and the `Observed:` fields, across every bounded context the feature touches, then a traceability table to the issues' acceptance criteria.

The per-context files are indexes of the features, by context: [design.md](design.md) (Test design), [proposal.md](proposal.md) (Proposal and decision), [teamcontext.md](teamcontext.md) (Team context), [contract.md](contract.md) (Contract governance), [traffic.md](traffic.md) (Traffic observation), [catalogue.md](catalogue.md) (Catalogue), [access.md](access.md) (Access).

| Feature | Contexts |
| --- | --- |
| [Contract inspection](contract-inspection/README.md) | Test design |
| [Nominal examples](nominal-examples/README.md) | Test design, Proposal and decision |
| [Examples of messages](event-examples/README.md) | Test design, Proposal and decision |
| [Examples of a GraphQL API](graphql-examples/README.md) | Test design, Proposal and decision |
| [Examples of a gRPC service](grpc-examples/README.md) | Test design, Proposal and decision |
| [Examples of a GraphQL API from its traffic](graphql-traffic/README.md) | Test design, Proposal and decision (reads Traffic observation) |
| [Proposal review](proposal-review/README.md) | Proposal and decision |
| [Team space](team-space/README.md) | Team context, Test design |
| [Declared errors and constraint negatives](declared-errors/README.md) | Test design, Proposal and decision |
| [Boundary values and equivalence partitions](boundary-values-and-partitions/README.md) | Test design, Proposal and decision |
| [Pull request description](pull-request-description/README.md) | Proposal and decision |
| [Value resolution](value-resolution/README.md) | Team context, Test design, Proposal and decision |
| [Team dictionaries](team-dictionaries/README.md) | Team context, Test design, Proposal and decision |
| [LLM simulation](llm-simulation/README.md) | Test design |
| [Gherkin scenarios](gherkin-scenarios/README.md) | Test design, Team context, Proposal and decision |
| [Decision journal](decision-journal/README.md) | Proposal and decision |
| [Delivery preview and checks](delivery-preview/README.md) | Proposal and decision, Test design |
| [Contracts imported in Microcks](microcks-contracts/README.md) | Test design |
| [Contracts read in git repositories](repository-contracts/README.md) | Test design, Team context |
| [Pull request delivery](pull-request-delivery/README.md) | Proposal and decision, Team context |
| [Pipeline generation](pipeline-generation/README.md) | Proposal and decision, Test design, Contract governance |
| [Screen commands](screen-commands/README.md) | Traffic observation, Test design, Proposal and decision (entry point only) |
| [First launch](first-launch/README.md) | Team context, Test design |
| [Coverage by operation and technique](coverage/README.md) | Proposal and decision, Test design |
| [The overview](overview/README.md) | Proposal and decision, entry point (reads Team context, Test design) |
| [Team folder editing](team-folder-editing/README.md) | Team context, Proposal and decision |
| [Contract audit](contract-audit/README.md) | Contract governance, Test design, Team context |
| [Contract compatibility](contract-compatibility/README.md) | Contract governance, Proposal and decision, Catalogue |
| [Contract correction](contract-correction/README.md) | Contract governance, Test design, Team context, Proposal and decision |
| [Traffic reception](traffic-reception/README.md) | Traffic observation, Test design, Proposal and decision |
| [API ownership](api-ownership/README.md) | Team context, Test design, Contract governance |
| [HAR import](har-import/README.md) | Traffic observation, Test design |
| [Path patterns](path-patterns/README.md) | Test design, Team context, Traffic observation |
| [Traffic deduplication](traffic-deduplication/README.md) | Test design, Proposal and decision |
| [Unstable and masked fields](unstable-and-masked-fields/README.md) | Test design, Team context, Proposal and decision |
| [Flow binding](flow-binding/README.md) | Traffic observation, Test design, Team context, Contract governance |
| [Contract from traffic](contract-from-traffic/README.md) | Test design, Proposal and decision, Traffic observation, Team context |
| [Contract coverage by traffic](contract-traffic-coverage/README.md) | Test design, Traffic observation |
| [Field divergences](field-divergences/README.md) | Traffic observation, Test design |
| [Workflows from Gherkin scenarios](scenario-workflows/README.md) | Test design, Team context, Traffic observation, Contract governance, Proposal and decision |
| [Workflows from correlated traffic](traffic-workflows/README.md) | Test design, Traffic observation, Team context, Proposal and decision |
| [Divergence follow-up](divergence-follow-up/README.md) | Test design, Contract governance, Proposal and decision, Team context |
| [AI gap filling](ai-gap-filling/README.md) | Team context, Test design |
| [AI provider administration](ai-provider-administration/README.md) | Test design, entry point |
| [Resource lifecycle](resource-lifecycle/README.md) | Test design, Team context, Proposal and decision, entry point |
| [Team memory](team-memory/README.md) | Team context, Proposal and decision, Test design |
| [Examples of an existing Arazzo](arazzo-examples/README.md) | Test design, Proposal and decision, entry point |
| [Dictionary values from traffic](traffic-dictionary-values/README.md) | Test design, Team context, Proposal and decision, Traffic observation |
| [Team skills and agents](team-skills/README.md) | Team context, Test design |
| [Confidence score](confidence-score/README.md) | Proposal and decision, Team context |
| [Automatic acceptance](automatic-acceptance/README.md) | Proposal and decision, Team context |
| [Automatic merge](automatic-merge/README.md) | Proposal and decision, Team context |
| [Algorithm catalogue](algorithm-catalogue/README.md) | Test design, Team context |
| [Space settings](space-settings/README.md) | Team context, Proposal and decision, entry point |
| [Delivered examples journal](delivered-examples/README.md) | Proposal and decision, entry point |
| [Proposed contracts](proposed-contracts/README.md) | Proposal and decision, entry point |
| [API catalogue](api-catalogue/README.md) | Catalogue, reads Test design, Contract governance and Team context, entry point |
| [Traffic counts](traffic-counts/README.md) | Test design, Traffic observation, Catalogue, entry point |
| [Operation page](operation-page/README.md) | Catalogue, reads Test design and Contract governance, entry point |
| [Card of the agent of an API](agent-cards/README.md) | Catalogue, reads Test design, entry point |
| [Evolutions of a contract proposed by an agent](contract-evolutions/README.md) | Catalogue, entry point |
| [Guides of an API](api-guides/README.md) | Catalogue, reads Test design, entry point |
| [Reviewed and delivered examples](reviewed-examples/README.md) | Catalogue, Proposal and decision, entry point |
| [Catalogue search](catalogue-search/README.md) | Catalogue, entry point |
| [Agent context](agent-context/README.md) | Catalogue, entry point |
| [Team context for an agent](agent-team-context/README.md) | Team context, entry point, API Foundry MCP |
| [Portal navigation](portal-navigation/README.md) | entry point (reads Catalogue) |
| [Migration guides](migration-guides/README.md) | Catalogue, entry point |
| [Replay of a proposed version](version-replay/README.md) | Catalogue, reads Team context, entry point |
| [Notices to the consumers of a proposed version](consumer-notices/README.md) | Catalogue, Team context, entry point |
| [Release calendar](release-calendar/README.md) | Catalogue, entry point |
| [Teams migrated to the new version](team-migrations/README.md) | Catalogue, reads Test design and Team context, entry point |
| [Typed client generation](client-generation/README.md) | Catalogue, ClientGeneration, Contract governance, entry points |
| [Call of an operation from the command line](operation-call/README.md) | Catalogue, entry points |
| [Sheets of an API for an agent](agent-sheets/README.md) | Catalogue, entry points |
| [Discovery of the APIs from the command line](api-discovery/README.md) | Catalogue, entry points |
| [Calls touched by a new version of an API](client-migration/README.md) | ClientGeneration, reads Catalogue, entry point |
| [API visibility](api-visibility/README.md) | Catalogue, entry point |
| [Recette address of an API](recette-addresses/README.md) | Catalogue, entry point |
| [Openings of an API to partner companies](partner-openings/README.md) | Catalogue, Shared (security), entry point |
| [Open part of an API at the partner portal](partner-content/README.md) | Catalogue, entry point |
| [Partner companies welcomed by their federated identity](partner-companies/README.md) | Catalogue, Shared (security), entry point |
| [Masks on an API for its partners](partner-masks/README.md) | Catalogue, Contract governance, entry point |
| [Mocks dedicated to partner companies](partner-mocks/README.md) | Catalogue, entry point |
| [Change notices of the partner portal](partner-changes/README.md) | Catalogue, entry point |
| [Roles in a team space](space-roles/README.md) | Access, entry point |
| [Rights on a single API](api-rights/README.md) | Access, Catalogue, entry point |
| [Creation and name of a team space](space-creation/README.md) | Access, Team context, Proposal and decision, entry point |
| [Archive a team space](space-archives/README.md) | Access, Team context, Catalogue, Traffic, Proposal and decision, entry point |
| [Repositories of a team space](space-repositories/README.md) | Team context, Access, Catalogue, entry point |
| [Assignment of an API to a team space](api-assignments/README.md) | Team context, Access, Catalogue, entry point |
| [Claim an API without owner](api-claims/README.md) | Team context, Access, Catalogue, entry point |
| [Delete an API from the catalogue](api-deletion/README.md) | Catalogue, Team context, Access, entry point |
| [Personal token for the command line](personal-tokens/README.md) | Access, Shared (security), entry points |
| [Connect an agent](agent-connection/README.md) | Access, Shared (security), API Foundry MCP, entry points |
| [Ask again for a creation without making it twice](repeatable-calls/README.md) | Access, entry point |
| [Ask to join a team space](join-requests/README.md) | Access, entry point |
| [Identity provider](identity-provider/README.md) | Access, entry point |
| [Trusted forges](trusted-forges/README.md) | Access, entry point |
| [Trusted pipelines](trusted-pipelines/README.md) | Access, entry point |
| [Points of a contract](contract-score/README.md) | Contract scores, Catalogue, entry point |

A story that extends a feature edits that feature's folder; a story that brings a new feature adds a folder and a row here and in the index of each context it touches. Slices are named by what they do, never numbered.
