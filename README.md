# Microcks Foundry

[![CI](https://github.com/SebastienDegodez/microcks-foundry/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/SebastienDegodez/microcks-foundry/actions/workflows/ci.yml)
[![CodeQL](https://github.com/SebastienDegodez/microcks-foundry/actions/workflows/codeql.yml/badge.svg?branch=main)](https://github.com/SebastienDegodez/microcks-foundry/actions/workflows/codeql.yml)
[![Licence Apache 2.0](https://img.shields.io/badge/licence-Apache%202.0-blue.svg)](LICENSE)

**L'atelier qui fabrique, à côté de Microcks, les exemples et les contrats que Microcks consomme : Foundry propose, l'humain décide.**

Les équipes QA et développement écrivent leurs exemples Microcks à la main : c'est long, rarement exhaustif, et ces
exemples vieillissent dès que le contrat ou l'implémentation change. Foundry construit ces artefacts à partir de trois
sources (les contrats OpenAPI existants, les scénarios Gherkin et, si l'équipe le veut, le trafic observé en
pré-production), avec des techniques de test nommées, puis les soumet à une revue humaine avant de les livrer en pull
request ou en ZIP.

| Pour qui | Ce que Foundry lui apporte |
| --- | --- |
| **QA** (Claire) | Des jeux d'APIExamples conçus par partitions d'équivalence et valeurs limites, chacun étiqueté avec sa technique, relus et validés sans ouvrir git |
| **Développeur** (Karim) | Contrat et exemples de son API générés depuis l'IHM ou depuis son pipeline en CLI |
| **Propriétaire de contrat** (Inès) | Un audit expliqué de son contrat, un correctif minimal, et les écarts entre son contrat et le trafic réel |
| **Plateforme** (Nadia) | Une instance partagée, un espace isolé par équipe, déployée par un chart Helm |

Foundry est un projet compagnon **pour Microcks** : il ne sert aucun mock, n'exécute aucun test et ne rend aucun
verdict. Microcks importe les artefacts, simule les API et teste les implémentations.

<!-- VIDEO: lien YouTube à ajouter -->

![Foundry ouvert depuis la navigation de Microcks v2 (thème Deep Ink) : audit des contrats Order API et Payment API, constats et carte de correction](docs/ui/screenshots/v2-audit-contracts-dark.png)

<sub>Foundry intégré au shell Microcks v2, thème Deep Ink hérité de Microcks. Les captures `v2-` de cette page précèdent
le mode intégré actuel : le sélecteur « Language » qu'elles montrent n'apparaît plus dans Microcks, la langue et les
couleurs viennent de Microcks.</sub>

## Sommaire

- [Comment ça marche](#comment-ça-marche)
- [Deux modes : autonome ou intégré à Microcks](#deux-modes--autonome-ou-intégré-à-microcks)
- [Ce que fait Foundry](#ce-que-fait-foundry)
- [Principes](#principes)
- [Démarrer](#démarrer)
- [État d'avancement](#état-davancement)
- [Architecture](#architecture)
- [Compilation et tests](#compilation-et-tests)
- [Contribuer et licence](#contribuer-et-licence)

## Comment ça marche

```mermaid
flowchart LR
  subgraph Sources
    C[Contrats OpenAPI<br/>Microcks, GitHub, Azure DevOps]
    G[Scénarios Gherkin]
    D[Dictionnaires et règles<br/>de l'équipe]
    T[Trafic pré-prod<br/>OTLP ou HAR]
  end
  subgraph Foundry
    K[Algorithmes déterministes<br/>versionnés, graine de l'équipe]
    A[Audit du contrat<br/>et écarts avec le trafic]
    R[Revue humaine<br/>accepter, corriger, rejeter]
    P[Prévisualisation<br/>diff et contrôles]
  end
  C --> K
  G --> K
  D --> K
  T --> K
  C --> A
  T --> A
  K --> R --> P
  A --> P
  P -->|décision humaine| PR[Pull request<br/>GitHub / Azure DevOps]
  P -->|décision humaine| Z[Archive ZIP]
  PR --> M[(Microcks importe,<br/>simule et teste)]
  Z --> M
```

Rien ne quitte Foundry sans être passé par la revue puis la prévisualisation : la pull request ou le ZIP est la seule
sortie, et Microcks ne déclenche jamais rien dans Foundry.

## Deux modes : autonome ou intégré à Microcks

Le même web component `<microcks-foundry>` s'ouvre de deux façons.

```mermaid
flowchart LR
  subgraph Autonome["Mode autonome : le shell de Foundry (index.html)"]
    C1[Choix de la langue<br/>EN / FR] --> I[shell de Foundry]
    T1[Choix des couleurs<br/>clair Paper / sombre Deep Ink] --> I
    I --> S[(Navigateur<br/>retient les choix)]
    I -->|"attributs lang et theme"| E1[microcks-foundry]
  end
  subgraph Integre["Mode intégré : dans Microcks"]
    M[Microcks<br/>session, thème, langue] -->|hérités| E2["microcks-foundry<br/>host=microcks"]
  end
  E1 --> API[API de Foundry]
  E2 -->|jeton de la session Microcks| API
```

| | Mode autonome | Intégré à Microcks |
| --- | --- | --- |
| Ouverture | la page de Foundry (`/`) | l'entrée « Foundry » de la navigation de Microcks (extension `component/microcks-extension.js`) |
| Connexion | la connexion OIDC de Foundry | la session déjà ouverte dans Microcks, envoyée en jeton porteur ; aucune connexion de plus |
| Langue | choisie dans le shell de Foundry (EN / FR), sinon celle du navigateur ; le shell la passe au composant par son attribut `lang` | celle de Microcks (`<html lang>` de sa page), sinon celle du navigateur ; pas de sélecteur |
| Couleurs | choisies dans le shell de Foundry, clair (Paper) ou sombre (Deep Ink), sinon celles du système ; le shell les passe au composant par son attribut `theme` | le thème de Microcks, clair ou sombre, suivi sans rechargement ; pas de sélecteur |
| Mémoire des choix | le navigateur retient la langue et les couleurs (`foundry.language`, `foundry.theme`) | rien à retenir : tout vient de Microcks |
| Premier lancement | un espace sans configuration ouvre son parcours de premier lancement | s'ouvre sur la vue d'ensemble |

Le composant n'offre jamais de choix de langue ni de couleurs. Sa langue est, dans l'ordre : son attribut `lang` (donné
par le shell ou par un hôte), sinon le `<html lang>` de la page qui l'accueille (c'est ainsi que Microcks donne la
sienne), sinon celle du navigateur, sinon l'anglais ; il suit tout changement de cet attribut sans rechargement. Le
détail du contrat avec l'hôte est dans [Foundry inside Microcks](docs/domain/event-model/microcks-integration/README.md#host-contract).

## Ce que fait Foundry

Tout ce qui suit est construit sur `main` et couvert par des parcours Playwright de bout en bout (`*JourneyIT`). Les
captures viennent de ces parcours ([docs/ui/screenshots](docs/ui/screenshots/README.md)).

### 1. Du contrat aux exemples

- **APIExamples depuis un OpenAPI seul** : nominal, erreurs déclarées et un exemple négatif par contrainte (type,
  format, pattern, required). Aucune réponse d'erreur n'est inventée : si le contrat n'en déclare pas, Foundry le
  signale.
- **Techniques de test nommées** : `boundary.values v1` (valeurs limites) et `equivalence.partitions v1` (partitions
  d'équivalence) ; chaque exemple cite son algorithme et sa version.
- **Valeurs réalistes et tracées** : chaque valeur garde son origine (contrat, Gherkin, dictionnaire de l'équipe,
  générateurs `generators.format`) ; même contrat, même dictionnaire, même graine : mêmes fichiers.
- **Scénarios Gherkin** reliés aux exemples qu'ils produisent ; leurs tableaux `Examples` fournissent des valeurs.
- **Simulation de LLM** : des exemples pour un contrat compatible OpenAI, que Microcks sert à la place du modèle.
- **Couverture par opération et par technique**, visible avant toute livraison.

<img src="docs/ui/screenshots/review.png" alt="Revue des exemples : valeurs limites de price, origine de chaque valeur, exemple corrigé puis accepté par Claire, doublon rejeté avec sa raison" width="720">

### 2. Sources et livraison par pull request

- **Contrats lus** dans Microcks (API déjà importées, en lecture seule) et dans les dépôts **GitHub** (GitHub App) et
  **Azure DevOps** de l'équipe.
- **Prévisualisation avant livraison** : fichiers touchés, diff, raison de chaque changement, description de PR
  modifiable, et contrôles (OpenAPI valide, APIExamples valides contre `v1alpha1`, clés d'opération conformes, absence
  de secret).
- **Livraison** en branche et pull request GitHub ou Azure DevOps, ou en ZIP ; **journal des décisions** : qui a
  accepté, corrigé ou rejeté quoi, et quand.
- **Propriété des API** : une API appartient à l'équipe liée au dépôt de son importeur Microcks ; seule cette équipe la
  modifie, les autres la lisent comme API commune.

<img src="docs/ui/screenshots/v2-sources-contracts-light.png" alt="Écran Sources dans le shell Microcks v2 : contrats de l'équipe et correspondance du trafic" width="720">

### 3. Audit des contrats et SARIF

- **Audit déterministe** : validité, réponses d'erreur manquantes, exemples absents, nommage ; chaque constat nomme sa
  règle, sa version, l'endroit visé et pourquoi c'est un problème.
- **Règles réglables par équipe** (erreur, avertissement, désactivée), dont un jeu de sécurité inspiré de l'OWASP API
  Top 10.
- **Rapport SARIF 2.1.0** téléchargeable depuis l'IHM ou écrit par la CLI, lisible par les outils de revue de code.
- **Correction en patch minimal** (seules les lignes concernées changent) et **alerte de changement cassant** avec
  version majeure suggérée (`diff.classifier v1`).

<img src="docs/ui/screenshots/v2-audit-contracts-light.png" alt="Audit des contrats : Order API 1.3 lue dans git et dans Microcks, ses constats et la carte de correction" width="720">

### 4. Trafic : du trafic observé aux exemples et aux écarts

- **Réception OTLP directe** depuis un OpenTelemetry Collector standard : gRPC (4317), HTTP/protobuf et HTTP/JSON
  (4318), jeton d'équipe en en-tête ; file bornée qui répond 429 plutôt que de gêner l'émetteur.
- **Import HAR** comme source de trafic ; un HAR qui contient un en-tête sensible non masqué (`Authorization`…) est
  refusé et rien n'est conservé.
- **Motifs de chemin nommés** (`/orders/{orderId}`, jamais `{param1}`), confirmés par un humain.
- **Dédoublonnage** par classe d'équivalence (`traffic.dedup v1`) : un exemple candidat par cas, avec le nombre
  d'appels qu'il représente.
- **Champs instables** (horodatages, identifiants) rendus en expressions dynamiques Microcks ; **valeurs masquées** par
  l'émetteur remplacées par des valeurs synthétiques de même format.
- **Rattachement de chaque flux à son contrat** par `service.name`, label d'APIMetadata ou `.foundry/mappings.yaml`.
- **Contrat depuis le trafic** : un OpenAPI consolidé pour un flux sans contrat (`schema.inference v1`), les conflits de
  type signalés, jamais tranchés.
- **Écarts au niveau du champ** : classés cassants ou non, avec la proportion d'appels concernés et les traces de
  preuve.
- **Couverture du contrat par le trafic** : opérations documentées jamais observées, opérations et paramètres observés
  non documentés.

<img src="docs/ui/screenshots/v2-review-traffic-classes-light.png" alt="Revue des candidats issus du trafic : un exemple par classe, 30, 8 et 1 appels, un appel hors contrat signalé" width="720">

### 5. Une IHM de revue intégrée à Microcks

- **Web component `<microcks-foundry>`** : ouvert depuis la navigation de Microcks avec la session, le thème (Paper ou
  Deep Ink) et la langue de l'hôte, ou autonome dans le shell de Foundry, qui choisit la langue et les couleurs, avec un
  parcours de premier lancement ([deux modes](#deux-modes--autonome-ou-intégré-à-microcks)).
- **Revue** : accepter, corriger, rejeter chaque exemple ; **éditeur** avec validation du schéma en direct.
- **Parité IHM / CLI** : chaque action de l'écran de revue a sa commande `foundry review` ; l'import HAR (`foundry traffic --har`), les écarts (`foundry divergences`), les workflows Arazzo (`foundry workflows`), la correction d'audit (`foundry correction`) et la pull request (`foundry pr`) ont aussi la leur, avec des codes de retour exploitables en pipeline et `--lang fr`.

### 6. Espaces d'équipe, propriété, français et anglais

- **Un espace isolé par équipe**, désigné par la revendication `groups` du jeton OIDC, configuré par son dossier
  `.foundry/` (graine, langue des PR, dépôts, dictionnaires, règles d'audit).
- **Dictionnaires et seuil de confiance** édités dans l'IHM, livrés en pull request, jamais écrits en direct.
- **Français et anglais** : IHM, CLI, explications et descriptions de PR ; la langue de l'IHM est celle que la personne
  choisit dans le shell de Foundry en mode autonome, celle de Microcks une fois intégré ; celle des PR est celle de l'équipe ; les artefacts ne
  sont jamais traduits.

## Principes

| Principe | Concrètement |
| --- | --- |
| **L'humain d'abord** | Foundry propose, l'humain décide. Chaque proposition montre l'algorithme qui l'a produite et ses preuves ; chaque décision est tracée avec son auteur. Toute sortie passe par un diff relu. |
| **Déterministe** | Un catalogue d'algorithmes versionnés (`boundary.values v1`, `traffic.dedup v1`…). Même contrat, même dictionnaire et même graine donnent les mêmes fichiers. |
| **Aucun secret ne sort** | Les valeurs Helm nomment des Secrets existants, jamais un secret ; le contrôle « absence de secret » bloque la livraison ; un HAR avec un en-tête sensible non masqué est refusé ; le trafic brut n'est jamais commité. |
| **IA optionnelle** | Le PRD fait de l'IA un complément désactivé par défaut, dont les sorties sont séparées et signalées ; toute la chaîne fonctionne sans elle. Aucun moteur IA n'est encore branché (EP-006, à venir). |
| **À côté de Microcks, jamais à sa place** | Foundry ne sert aucun mock, ne teste aucune implémentation, ne rend aucun score de conformité et n'altère jamais le trafic qu'il observe. |
| **Hors production** | Seuls les environnements amont sont branchés ; rétention du trafic de 7 jours par défaut, réglable par espace. |

## Démarrer

Aucune release n'est encore publiée : on construit Foundry depuis les sources. JDK 21 et Maven 3.9 ou
ultérieur sont requis ; Docker pour l'image et les tests d'intégration (Testcontainers).

### Construire et tester

```shell
mvn verify
```

### En local avec Quarkus (mode dev)

Foundry a besoin d'un fournisseur OIDC dont les jetons portent une revendication `groups` (les espaces de la personne)
et d'un dossier contenant un sous-dossier `<espace>/.foundry/` par équipe. Les connexions à Microcks, GitHub, Azure
DevOps et au récepteur OTLP sont facultatives ; la liste complète des variables est dans
[CONTRIBUTING.md](CONTRIBUTING.md).

```shell
export FOUNDRY_OIDC_AUTH_SERVER_URL=https://idp.example.com/realms/foundry
export FOUNDRY_OIDC_CLIENT_ID=microcks-foundry
export FOUNDRY_TEAM_SPACES_DIRECTORY=/srv/foundry/team-spaces
export FOUNDRY_DECISIONS_DIRECTORY=/var/lib/foundry/decisions
export FOUNDRY_MICROCKS_URL=http://localhost:8585        # facultatif : les API importées dans Microcks
mvn -B -DskipTests install && mvn -f foundry-app/pom.xml quarkus:dev
```

Un exemple de dossier d'équipe : [`foundry-app/src/test/resources/team-spaces/payments-team/.foundry/`](foundry-app/src/test/resources/team-spaces/payments-team/.foundry/).

### Image Docker et chart Helm

```shell
mvn -B -pl foundry-app -am package -DskipTests
docker build --file foundry-app/src/main/docker/Dockerfile.jvm --tag foundry:dev foundry-app

kubectl -n foundry create secret generic foundry-oidc --from-file=client-secret=./client-secret
helm install foundry foundry-app/src/main/helm/foundry --namespace foundry \
  --set image.repository=foundry --set image.tag=dev \
  --set oidc.authServerUrl=https://sso.example.com/realms/foundry \
  --set oidc.existingSecret=foundry-oidc \
  --set microcks.url=http://microcks.microcks:8080
```

Les valeurs du chart (Microcks, GitHub App, Azure DevOps, OTLP, volumes, liaisons dépôt → équipe) sont décrites dans
[son README](foundry-app/src/main/helm/foundry/README.md). La CI installe le chart sur un cluster **kind** éphémère à
côté de Microcks et d'un Keycloak jetable (`foundry-app/src/test/kind/install-test.sh`, job « Install on kind »).

### En CLI, dans un pipeline

```shell
mvn -B -DskipTests package
# Exemples depuis un contrat, dans un dossier qui contient le .foundry/ de l'équipe
java -jar foundry-cli/target/foundry-cli.jar generate --contract openapi.yaml --out zip --output-directory build/foundry
# Depuis une API déjà importée dans Microcks
java -jar foundry-cli/target/foundry-cli.jar generate --contract "microcks:Order API:1.0" --microcks-url http://localhost:8585
# Audit et rapport SARIF
java -jar foundry-cli/target/foundry-cli.jar audit --contract openapi.yaml --sarif openapi.sarif
# Revue d'une proposition de l'instance partagée (FOUNDRY_URL, FOUNDRY_TOKEN)
java -jar foundry-cli/target/foundry-cli.jar review list --proposal <id>
```

Le code de retour ne reflète que la validité des artefacts produits : `0` valides, `2` un contrôle échoue (ou un
constat d'audit de niveau erreur), `64` erreur d'usage, `1` génération impossible.

## État d'avancement

Le backlog suit le [PRD](docs/PRD.md) : 7 epics, livrés par tranches. État relevé sur GitHub (issues et pull requests
fusionnées).

| Epic | Contenu | État |
| --- | --- | --- |
| [EP-001](https://github.com/SebastienDegodez/microcks-foundry/issues/9) Conception des exemples | ZIP d'exemples, Helm, espace d'équipe, valeurs tracées, erreurs et négatifs, valeurs limites et partitions, Gherkin, dictionnaires, simulation de LLM, FR/EN | **Livré** : 10 stories sur 10 fusionnées (#8, #30 et #32 encore ouvertes, leurs PR #113, #110 et #111 fusionnées) |
| [EP-002](https://github.com/SebastienDegodez/microcks-foundry/issues/20) Sources et livraison | Prévisualisation et contrôles, journal des décisions, GitHub, Microcks, CLI, Azure DevOps | **Livré** : 6 stories sur 6 fermées |
| [EP-003](https://github.com/SebastienDegodez/microcks-foundry/issues/24) Audit des contrats | Audit et SARIF, règles par équipe et OWASP, patch minimal, changement cassant | **Livré** : 4 stories sur 4 fermées |
| [EP-004](https://github.com/SebastienDegodez/microcks-foundry/issues/33) Trafic et écarts | OTLP, HAR, motifs de chemin, dédoublonnage, champs instables et masqués, rattachement, contrat depuis le trafic, écarts au champ, couverture | **En cours** : 10 stories sur 11 fusionnées (#34 encore ouverte, sa PR #144 fusionnée) ; à venir : suite graduée d'un écart (#43) |
| [EP-005](https://github.com/SebastienDegodez/microcks-foundry/issues/48) Workflows Arazzo | Workflows depuis Gherkin ou appels corrélés, liens, cycle de vie | **À venir** : 0 story sur 5 |
| [EP-006](https://github.com/SebastienDegodez/microcks-foundry/issues/54) Contexte d'équipe, mémoire et IA | IA optionnelle en fichier signalé, fournisseurs, skills, mémoire, score de confiance | **À venir** : 0 story sur 7 |
| [EP-007](https://github.com/SebastienDegodez/microcks-foundry/issues/60) IHM de revue et intégration | Revue, éditeur, couverture, dictionnaires et seuil, intégration Microcks, premier lancement | **Livré** : 6 stories sur 6 fermées |

Les tickets d'epic restent ouverts tant que leurs critères « Terminé quand » ne sont pas cochés. Hors REST (GraphQL,
AsyncAPI, gRPC) : à venir, après REST.

## Architecture

Clean architecture et DDD : le domaine et les cas d'usage sont en Java pur ; les adaptateurs et les points d'entrée
dépendent d'eux, jamais l'inverse. Les tests ArchUnit de `foundry-app` protègent ces frontières et nomment la classe
ainsi que la dépendance interdite en cas de violation.

```mermaid
flowchart LR
  app[foundry-app<br/>Quarkus, IHM, OTLP] --> application[foundry-application<br/>cas d'usage et ports]
  cli[foundry-cli<br/>CLI] --> application
  app --> infrastructure[foundry-infrastructure<br/>adaptateurs]
  cli --> infrastructure
  infrastructure --> application
  application --> domain[foundry-domain<br/>cœur Java pur]
  infrastructure --> domain
```

| Module | Rôle |
| --- | --- |
| `foundry-domain` | Modèle et règles du domaine, catalogue d'algorithmes ; aucune dépendance d'exécution |
| `foundry-application` | Cas d'usage et ports ; dépend uniquement du domaine |
| `foundry-infrastructure` | Adaptateurs (Microcks, GitHub, Azure DevOps, OpenAPI, Gherkin, SARIF…) ; dépend des ports applicatifs et du domaine |
| `foundry-app` | Application Quarkus, web component `<microcks-foundry>` (Svelte), récepteur OTLP ; point de composition |
| `foundry-cli` | CLI `foundry` (picocli, sans Quarkus) ; point de composition |

Pour aller plus loin : [ARCHITECTURE.md](ARCHITECTURE.md) (frontières des modules),
[carte des contextes](docs/architecture/context-map.md), [modèle d'événements par fonctionnalité](docs/domain/event-model/README.md),
[PRD](docs/PRD.md) et ses [maquettes](docs/ui/).

## Compilation et tests

JDK 21 et Maven 3.9 ou ultérieur sont requis.

```shell
mvn verify
```

GitHub Actions exécute ce build à chaque pull request, avec les parcours Playwright, l'installation sur kind, les tests
de mutation du cœur et CodeQL. Après un push sur `main`, il construit et publie également l'exécutable natif Quarkus
comme artefact CI.

Pour construire l'exécutable natif localement avec Docker :

```shell
mvn -pl foundry-app -am package -Dnative -Dquarkus.native.container-build=true
```

## Contribuer et licence

Les règles de contribution (formatage, placement du code, tests, conteneurs partagés, mutation) sont dans
[CONTRIBUTING.md](CONTRIBUTING.md). Les commits suivent les Conventional Commits.

Foundry est un projet indépendant, compagnon de Microcks ; il n'est ni édité ni soutenu par le projet Microcks.
Distribué sous [licence Apache 2.0](LICENSE).
