<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/brand/logo-dark.svg">
    <img src="docs/brand/logo-light.svg" alt="API Foundry" width="360">
  </picture>
</p>

<p align="center">
  <strong>Les jeux de données de vos API, prêts pour Microcks.<br>
  Et tout ce qu'il faut savoir de vos API, pour les développeurs et leurs agents IA.</strong>
</p>

<p align="center">
  <a href="https://github.com/SebastienDegodez/api-foundry/actions/workflows/ci.yml"><img src="https://github.com/SebastienDegodez/api-foundry/actions/workflows/ci.yml/badge.svg?branch=main" alt="CI"></a>
  <a href="https://github.com/SebastienDegodez/api-foundry/actions/workflows/codeql.yml"><img src="https://github.com/SebastienDegodez/api-foundry/actions/workflows/codeql.yml/badge.svg?branch=main" alt="CodeQL"></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/licence-Apache%202.0-blue.svg" alt="Licence Apache 2.0"></a>
</p>

<p align="center">
  <img src="docs/readme/demo.gif" alt="Démo d'API Foundry : des exemples générés depuis un contrat, relus puis approuvés ; l'aperçu avant livraison ; l'audit d'un contrat et sa correction en pull request" width="720">
</p>

Écrire à la main les exemples d'une API pour Microcks, c'est long, rarement exhaustif, et ils vieillissent dès que le
contrat ou l'implémentation change. **API Foundry les fabrique pour vous** à partir de ce que vous avez déjà : vos
contrats OpenAPI, vos scénarios Gherkin et, si vous le voulez, le trafic observé hors production. Chaque proposition
dit d'où vient chaque valeur ; **vous relisez, vous décidez**, et rien ne part sans votre accord (sauf si l'équipe
active elle-même l'acceptation automatique au-dessus d'un seuil), en pull request ou en ZIP. Microcks importe les
exemples et les contrats, simule vos API et teste vos implémentations.

## Ce qu'API Foundry produit pour Microcks

| Jeu de données | À partir de | Comment |
| --- | --- | --- |
| **Exemples** (`APIExamples`) | Un contrat, des scénarios Gherkin, le trafic | Techniques de test nommées : valeurs limites, partitions d'équivalence, transitions d'état, erreurs déclarées |
| **Contrats** OpenAPI | Le trafic d'un service sans contrat | Un contrat consolidé, paramètres nommés, conflits de type signalés et jamais tranchés |
| **Corrections** de contrat | L'audit d'un contrat | Un patch minimal, avec alerte de changement cassant et version suggérée |
| **Workflows** Arazzo | Scénarios Gherkin ou appels corrélés | Étapes, liens entre opérations et critères de succès, validés et téléchargeables (Microcks ne les importe pas encore) |
| **Dictionnaires** d'équipe | Valeurs observées dans le trafic | Proposés à la revue, livrés en pull request |

Même contrat, même dictionnaire, même graine (seed) : mêmes fichiers. Les algorithmes sont versionnés (`boundary.values v1`,
`traffic.dedup v1`…) et chaque exemple cite celui qui l'a produit.

<img src="docs/readme/examples.png" alt="Revue des exemples générés : technique de chaque exemple, origine de chaque valeur, aperçu et explication « Pourquoi cet exemple »" width="880">

## Ce qu'API Foundry sait de vos API

API Foundry lit vos API là où elles vivent (Microcks, GitHub, Azure DevOps, le trafic) et en tire ce qu'un
développeur, ou l'agent IA qui code avec lui, a besoin de savoir avant d'y toucher :

- **Un audit expliqué** de chaque contrat : validité, erreurs manquantes, nommage, règles de sécurité inspirées de
  l'OWASP API Top 10, réglables par équipe ; rapport SARIF pour vos outils de revue de code.
- **L'écart entre le contrat et la réalité** : opérations jamais appelées, appels non documentés, champs qui divergent,
  chaque écart classé cassant ou non avec ses preuves. « Qui a raison ? » : l'équipe tranche, et API Foundry propose la
  mise à jour du contrat ou le test Microcks qui va avec.
- **La couverture** de chaque contrat : par opération et par technique de test, et par le trafic observé.
- **Qui est responsable de quelle API** : l'équipe liée au dépôt du contrat. Les autres équipes la consultent, seule la
  propriétaire la modifie ; une API sans propriétaire ne montre que son nom,
  son protocole, sa version et sa date d'import, et personne ne la modifie.
- **Le contexte de l'équipe** : dictionnaires, règles, skills (consignes pour l'IA) et mémoire (valeurs apprises en
  revue), versionnés dans le dépôt, que les agents IA lisent comme les humains.
- **Une CLI** pour les actions principales (`foundry generate`, `audit`, `correction`, `traffic`, `divergences`,
  `workflows`, `review`, `pr`, `client generate`, `call`), avec des codes de retour faits pour les pipelines et les
  agents.
- **Une IA sous contrôle** : désactivée par défaut, fournisseurs choisis par l'instance, appels journalisés et visibles
  par les administrateurs.

Prochaine étape : [le portail de vos API](#ce-qui-arrive--le-portail-de-vos-api), sous la même marque.

<table>
  <tr>
    <td width="50%"><img src="docs/readme/audit.png" alt="Audit d'un contrat : constat expliqué, règle et version, correction proposée"></td>
    <td width="50%"><img src="docs/readme/traffic.png" alt="Contrat face au trafic : opérations non documentées et non observées, impact de chaque écart"></td>
  </tr>
  <tr>
    <td><img src="docs/readme/workflows.png" alt="Workflows Arazzo construits depuis des scénarios Gherkin : étapes, liens et critères de succès"></td>
    <td><img src="docs/readme/context.png" alt="Contexte de l'équipe : dictionnaires, mémoire, skills et agents, IA optionnelle"></td>
  </tr>
</table>

## Comment ça marche

<img src="docs/readme/overview.png" alt="Vue d'ensemble d'une équipe : propositions en attente, contrats, écarts entre contrat et trafic, journal des décisions" width="880">

```mermaid
flowchart LR
  subgraph Sources
    C[Contrats OpenAPI<br/>Microcks, GitHub, Azure DevOps]
    G[Scénarios Gherkin]
    T[Trafic hors production<br/>OTLP ou HAR]
    X[Contexte de l'équipe<br/>dictionnaires, règles, skills]
  end
  subgraph F[API Foundry]
    K[Algorithmes déterministes<br/>IA optionnelle et signalée]
    R[Revue humaine<br/>accepter, corriger, rejeter]
    I[Connaissance des API<br/>audit, écarts, couverture]
  end
  C --> K
  G --> K
  T --> K
  X --> K
  C --> I
  T --> I
  K --> R
  R -->|pull request ou ZIP| M[(Microcks<br/>simule et teste)]
  I --> D[Développeurs<br/>et agents IA]
```

### Un seul jeu de données pour toute l'entreprise

API Foundry est au centre : les contrats, exemples et workflows qu'il produit et que l'équipe relit vivent dans le
dépôt de chaque API. Ce sont les mêmes fichiers partout : sur le poste du développeur, dans la pipeline, dans les tests
de contrat de la qualification. Le jeu de données devient unique pour l'entreprise.

```mermaid
flowchart LR
  S[Contrats, scénarios Gherkin,<br/>trafic hors production] --> F
  subgraph F[API Foundry]
    DS[(Un seul jeu de données<br/>contrats, exemples,<br/>workflows Arazzo<br/>relus et versionnés)]
  end
  DS --> L[Développeur<br/>en local, Microcks<br/>et Testcontainers]
  DS --> CI[Pipeline CI<br/>mocks et tests<br/>avec Microcks]
  DS --> Q[Qualification<br/>tests de contrat<br/>Microcks]
  DS --> A[Agents de code<br/>codent contre<br/>de vrais exemples]
  R[Architectes] -.-|voient et accompagnent,<br/>parcours Arazzo| F
  classDef core fill:#0A192F,stroke:#FF5722,color:#FFFFFF
  class DS core
  style F fill:#FFE8DF,stroke:#FF5722,color:#0A192F
```

Et, plus technique, d'où viennent les données et où elles repartent :

```mermaid
flowchart LR
  subgraph IN[Sources]
    MK[Microcks<br/>contrats et exemples<br/>existants, en lecture]
    GIT[Git : GitHub<br/>ou Azure DevOps<br/>contrats, Gherkin]
    OT[OpenTelemetry Collector<br/>OTLP gRPC 4317,<br/>HTTP 4318]
    HAR[Fichiers HAR<br/>secrets refusés]
    CTX[Dossier .foundry/<br/>dictionnaires, règles,<br/>skills, mémoire]
    IDP[Fournisseur OIDC<br/>équipes via groups]
  end
  subgraph F[API Foundry]
    ALG[Algorithmes versionnés<br/>et revue humaine]
  end
  AI[IA optionnelle,<br/>désactivée par défaut<br/>Copilot CLI ou compatible OpenAI] -.-> ALG
  MK --> ALG
  GIT --> ALG
  OT --> ALG
  HAR --> ALG
  CTX --> ALG
  IDP --> ALG
  ALG -->|pull request| PR[GitHub, Azure DevOps<br/>exemples, contrats,<br/>corrections, dictionnaires]
  ALG --> ZIP[ZIP APIExamples<br/>pour Microcks]
  ALG --> SARIF[Rapport SARIF]
  ALG --> ARZ[Workflows Arazzo]
  ALG --> CLI[CLI foundry<br/>codes de retour<br/>pour la CI]
  PR --> MK2[(Microcks importe<br/>depuis le dépôt :<br/>mocks et tests)]
  ALG -.-> NEXT[À venir :<br/>portail et MCP]
  style NEXT stroke-dasharray: 5 5
  style F fill:#FFE8DF,stroke:#FF5722,color:#0A192F
  style IN fill:#F4F6F9,stroke:#D9DEE6,color:#0A192F
```

- **Le développeur** lance ses tests contre un Microcks local qui sert les mêmes exemples que ceux de la pipeline.
- **La CI et la qualification** testent l'implémentation contre le même contrat : un écart se voit une fois, au même endroit.
- **Les agents de code** devinent moins : ils lisent des exemples réels, valeurs limites et erreurs comprises.
- **Les architectes** lisent les parcours métier en Arazzo et accompagnent les développeurs et la QA sur des fichiers
  communs, pas sur des captures d'écran.

## Principes

- **Vous décidez.** API Foundry propose ; chaque décision est tracée avec son auteur, et chaque livraison montre son
  diff avant de partir. L'acceptation automatique n'existe que si l'équipe l'active.
- **Déterministe d'abord.** Toute la chaîne fonctionne sans IA. L'IA, si l'équipe l'active, ne comble que ce qu'aucun
  algorithme ne sait faire, et ses valeurs sont signalées.
- **Aucun secret ne sort.** Un HAR avec un en-tête sensible non masqué est refusé ; le contrôle « absence de secret »
  bloque la livraison ; le trafic brut n'est jamais commité.
- **À côté de Microcks, jamais à sa place.** API Foundry ne sert aucun mock et ne teste aucune implémentation.
- **Hors production.** API Foundry est conçu pour les environnements de recette et de pré-production.

## Ce qui arrive : le portail de vos API

> Le catalogue ci-dessous est l'écran actuel ; les autres images de cette section sont des maquettes.

Tout ce qu'API Foundry sait de vos API (contrats audités, écarts avec le trafic, exemples vérifiés, équipe
responsable) deviendra un portail : un catalogue que les développeurs consultent, et que leurs agents IA interrogent.

<img src="docs/readme/portal-catalogue.png" alt="Catalogue des API : une carte par API avec son nom, son type (REST, GraphQL, événements), sa description, son équipe et sa version ; une seule alerte, « changement cassant »" width="880">

Un agent qui code contre une API qu'il ne connaît pas devine : un champ, une règle, une erreur. Le portail lui donne
ce qu'il faut pour ne plus deviner.

- **Un contexte fiable.** Le contrat en vigueur, confronté au trafic de recette, avec ses règles métier et l'équipe
  qui en est responsable. Pas une page de wiki oubliée.
- **Des exemples vérifiés.** Chaque exemple a été relu par l'équipe et rejoué dans Microcks : l'agent écrit ses tests
  à partir de cas réels, erreurs comprises.
- **Un mock tout de suite.** Microcks sert le mock, le portail en donne l'adresse : l'agent code et teste sans attendre
  que le service existe ou soit disponible.
- **Les changements avant la casse.** Ce qui a changé depuis une version, cassant ou non, et qui consomme
  l'opération touchée.
- **Des SDK typés, en .NET, Java, Python et dans les autres langages de Kiota.** Générés depuis le contrat vérifié, testés avec ses
  exemples contre le mock, versionnés comme lui. Le développeur appelle des méthodes ; l'agent ne peut plus inventer
  un champ, une valeur d'énumération ou une erreur : le typage le signale.
- **Un serveur MCP.** Le catalogue exposé en outils pour les agents, en lecture, avec les droits de l'équipe. Une seule
  écriture : proposer une évolution de contrat, que l'équipe propriétaire relit comme toute autre proposition. Le même
  contexte existe en `llms.txt` et en Markdown par API.

<img src="docs/readme/portal-api.png" alt="Maquette d'une opération : corps de la requête avec les appels vus dans le trafic, exemples vérifiés rejoués dans Microcks, fiche de l'API, adresse du mock et contexte à copier pour un agent" width="880">

<img src="docs/readme/portal-sdk.png" alt="Maquette de l'onglet SDK d'une API : SDK .NET, Python et Java à jour, exemple d'appel typé en C#, provenance du SDK et vérifications avant publication" width="880">

<img src="docs/readme/portal-agents.png" alt="Maquette « Connecter un agent IA » : adresse du serveur MCP, droits de l'équipe, outils exposés, et une session où l'agent trouve l'API, code contre le mock et propose un changement de contrat en revue" width="880">

Dès aujourd'hui, les agents et les pipelines peuvent utiliser la CLI `foundry` (génération, audit, écarts, workflows,
revue, pull request…) et ses codes de retour.

## Démarrer

Aucune release n'est encore publiée : API Foundry se construit depuis les sources, avec le SDK .NET indiqué par
`global.json`, Node (version de la CI) pour l'interface web, et Docker pour l'image et les tests d'intégration.
Le serveur et la CLI sont en .NET compilé en Native AOT ; l'interface est un web component React, qui fonctionne seul
ou dans Microcks.

```shell
dotnet build Foundry.slnx -c Release                       # construire
dotnet test --solution Foundry.slnx -c Release             # tester
dotnet run --project src/Foundry.Api -c Release            # lancer le serveur en local (port 8080)
cd webui && npm ci && npm run dev                          # lancer l'interface web, qui appelle ce serveur
```

Pour tout lancer d'un coup sur un poste (Keycloak, Microcks, interface web) : [l'exemple docker compose](samples/docker-compose/README.md).

En local, API Foundry a besoin d'un fournisseur OIDC dont les jetons portent une revendication `groups` (les espaces
d'équipe) et d'un dossier contenant un `<espace>/.foundry/` par équipe ; Microcks, GitHub, Azure DevOps et le
récepteur OTLP sont facultatifs. Variables et exemple de dossier d'équipe : [CONTRIBUTING.md](CONTRIBUTING.md).

Pas encore disponible sur le serveur (il répond 501) : la correction d'un exemple en revue, l'enregistrement de la
mémoire de l'équipe et le journal du premier lancement.

| Pour | Voir |
| --- | --- |
| Apprendre, réussir une tâche, chercher un détail | [la documentation](https://sebastiendegodez.github.io/api-foundry.io/fr/), en français et en anglais : tutoriels, guides, références, explications |
| Déployer sur Kubernetes | [le chart Helm](deploy/helm/foundry/values.yaml) et [le déploiement](docs/architecture/deployment.md) |
| Ouvrir API Foundry dans Microcks | [Foundry dans Microcks](docs/domain/event-model/microcks-integration/README.md#host-contract) (session, thème et langue de Microcks) |
| Utiliser la CLI dans un pipeline | `dotnet run --project src/Foundry.Cli -- --help`, ou le binaire Native AOT `foundry --help` ; `0` artefacts valides, `1` génération impossible, `2` un contrôle échoue, une erreur d'audit ou un écart, `64` erreur d'usage |
| Comprendre l'architecture | [ARCHITECTURE.md](ARCHITECTURE.md), [carte des contextes](docs/architecture/context-map.md), [modèle d'événements](docs/domain/event-model/README.md) |
| Connaître le besoin | le [PRD](docs/PRD.md) et les [epics](https://github.com/SebastienDegodez/api-foundry/issues?q=is%3Aissue+label%3Aepic) |
| Respecter l'identité visuelle | [DESIGN.md](DESIGN.md) |

## Contribuer et licence

Les règles de contribution (formatage, placement du code, tests, mutation) sont dans [CONTRIBUTING.md](CONTRIBUTING.md) ;
les commits suivent les Conventional Commits.

API Foundry est un projet indépendant, compagnon de [Microcks](https://microcks.io) ; il n'est ni édité ni soutenu par
le projet Microcks. Distribué sous [licence Apache 2.0](LICENSE).
