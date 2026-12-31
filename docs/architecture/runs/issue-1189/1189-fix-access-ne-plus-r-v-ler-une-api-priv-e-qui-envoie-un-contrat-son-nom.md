<!-- skraft-architecture-brief:v1
{"version":1,"issue":1189,"forge":"github","repository":"sebastiendegodez/api-foundry","bodySha256":"c8d014a4f5c2a55471c8e3ae2e7d24743cb17789f6cb46c8b974499923134c27","components":["foundry"],"criteria":[{"id":"AC-01","components":["foundry"],"adrs":[]},{"id":"AC-02","components":["foundry"],"adrs":[]},{"id":"AC-03","components":["foundry"],"adrs":[]}],"adrs":[],"documents":["docs/architecture/context-map.md","docs/domain/event-model/api-visibility/README.md","docs/domain/event-model/api-ownership/README.md"]}
-->

## Context

- Test design : la règle « qui peut changer une API », appliquée au contrat envoyé par son contenu.
- Catalogue : dit quelles API sont privées pour les équipes d'une personne (lecture seule).
- Proposal and decision : la suite d'une proposition déjà créée (pull request, fusion automatique, exemples livrés).

## Use cases

Règle commune : une API privée pour d'autres équipes est traitée comme un nom qu'aucune API ne porte. Elle est privée pour la personne quand le catalogue la dit privée et qu'aucun de ses espaces n'en est propriétaire maintenant (`HiddenApis`, avec le propriétaire actuel).

- Envoi d'un contrat par son contenu. Commandes et requêtes : `ProposeContractExamples`, `ProposeScenarioExamples`, `ProposeRepositoryContractExamples`, `FillExampleGaps` (fichier et dépôt), `GenerateArazzoExamples`, et les requêtes publiées des workflows depuis les scénarios et depuis le trafic (`ScenarioWorkflowsOf`, `TrafficWorkflowsOf`). Toutes passent par `IOwnedApis`. Il reste le seul endroit de la règle : il lit les espaces de la personne (`IUserAuthorization.TeamSpaces`) et `IHiddenApis`, puis admet une API cachée **avant** de regarder l'affectation par un administrateur et avant le propriétaire. Les deux refus actuels nomment ou révèlent l'API. Ensuite, le parcours est exactement celui d'un nom inconnu : mêmes droits sur l'espace choisi, même proposition, mêmes notes.
- Ensemble des API cachées pour cet envoi : les API **privées** seulement. La réponse actuelle de `IHiddenApis` contient aussi toutes les API supprimées du catalogue, internes comprises. L'utiliser telle quelle ouvrirait à tous le contrat d'une API interne supprimée, contre A2.9. Il faut donc une réponse « privées pour ces équipes » (new), publiée par le Catalogue (`ITeamSpaceApis`) sans les suppressions. Les lectures d'API de Microcks gardent la réponse actuelle.
- `OpenPullRequest` : le refus lié à l'affectation (`AssignedApis`) ne s'applique pas à une API cachée à la personne. Sinon une API privée affectée par un administrateur serait nommée, avec son équipe, à l'ouverture de la pull request. Le contrôle du propriétaire du dépôt ne change pas.
- `MergeAutomatically` : de même, l'affectation d'une API privée à d'autres équipes ne retient pas la fusion (l'équipe est ici l'espace de la proposition).
- `ReadMicrocksExamples` : pour le journal d'un espace, une API privée pour cet espace est lue comme un nom que Microcks n'a pas. Sinon les exemples livrés montreraient ses versions.
- DELIVER met à jour l'event model : la « Known limit » de `api-visibility` disparaît ; `api-ownership` dit que, pour une API privée d'autres équipes, un contrat envoyé crée une proposition au lieu d'un refus.

## Scenario groups

1. Envoi d'un contrat (AC-01, AC-02, AC-03). D'abord `ProposeContractExamples` : API privée, comparée à `Unknown API` (même réponse, aucune équipe nommée) ; puis API interne toujours refusée en nommant l'équipe ; puis Inès, propriétaire, inchangée.
2. Même règle par les autres entrées (AC-01) : scénarios, dépôt, comblement par l'IA, Arazzo, workflows. Inclure une API privée **affectée** par un administrateur, et une personne de deux espaces dont l'un est propriétaire.
3. Suite de la proposition (AC-01) : pull request, fusion automatique, exemples livrés.

## Assumptions

- Une personne de plusieurs espaces dont l'un est propriétaire voit l'API, même si elle agit dans un autre espace : elle est refusée comme aujourd'hui, propriétaire nommé.
- Administrer l'instance ne change rien : un administrateur qui n'est pas de l'équipe est traité comme tout autre.
- **À accepter : la barrière se déplace.** Une autre équipe obtient maintenant une proposition sous le nom d'une API privée et peut ouvrir la pull request sur son propre dépôt. Si Microcks importe ce dépôt, son fichier d'exemples peut s'ajouter au mock de l'API privée. C'est déjà possible en écrivant le fichier à la main dans ce dépôt ; Foundry n'est plus un frein. Cela vaut aussi pour une proposition ancienne d'une équipe à qui l'API a été retirée puis rendue privée.
- **À accepter : une fuite reste pour une API privée sans propriétaire ou supprimée.** L'envoi répond comme pour un nom inconnu, mais accepter, corriger, approuver ou livrer la proposition est refusé avec « n'a pas de propriétaire » (A4.2, inchangé), et la fusion automatique la retient.
- Une API **supprimée** mais non privée reste refusée en nommant son équipe (A2.9, inchangé).
- Microcks lui-même ne cache rien (A5.5).
- `ProposeTrafficExamples` désigne l'API par son nom et non par un contrat : hors de cette histoire, non vérifié ici.
