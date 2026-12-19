# Étude : d'où le catalogue du portail tire ses données

| | |
|---|---|
| Statut | Étude, pour décision du propriétaire produit |
| Date | 2026-12-08 |
| Périmètre | Tranche P1 de [PRD-portal.md](../PRD-portal.md) (catalogue et pages d'opération), avec ce que P2 et P6 exigent déjà de ses données |
| Base | Ce que Foundry fait aujourd'hui, lu dans `src/` et `docs/architecture/` de ce dépôt |

## 1. En bref

- Foundry calcule déjà presque tout ce que le catalogue montre : propriétaire, version, audit, écarts, couverture par le trafic, décisions de revue.
- Mais il le calcule **à la demande, pour une seule équipe**, souvent **en mémoire d'une réplique**. Le catalogue, lui, montre toutes les API à toutes les équipes, daté, sans attendre.
- Il faut donc une **projection de lecture** dédiée au catalogue, alimentée en arrière-plan, séparée des espaces d'équipe, avec une vue par public (interne, chaque partenaire).
- Trois données manquent vraiment : les **consommateurs**, le **rejeu dans Microcks** des exemples et l'**état « contrat proposé »**. Le trafic doit aussi survivre à un redémarrage, au moins sous forme de comptes.
- Recommandation : une projection sur le répertoire partagé derrière un port, un index de recherche en mémoire, un rafraîchissement automatique. PostgreSQL plus tard si le mode SaaS multi-entreprise se confirme.

## 2. Ce que Foundry sait déjà

| Donnée | Où elle naît | Où elle vit | Preuve |
|---|---|---|---|
| Liste des API REST, nom, version, labels | Microcks, lu en `GET` (`/api/services`, `/api/jobs`, `/api/resources/service/{id}`) | Nulle part : relu à chaque appel, sans cache | `src/Foundry.Infrastructure/Microcks/MicrocksRestContracts.cs` |
| Propriétaire d'une API | Dépôt de l'importeur principal, lié à une équipe par un administrateur ; sinon « API commune » ; « propriétaire inconnu » si l'importeur a perdu son lien | Calculé à chaque lecture | `src/Foundry.Application/TeamSpace/TeamSpaceRepositoryOwners.cs`, `src/Foundry.Infrastructure/TeamContext/ConfiguredTeamBindings.cs`, `docs/domain/event-model/api-ownership/README.md` |
| Contrats lus dans git | Dépôt déclaré au premier lancement, motif de fichiers | Relu à la demande | `src/Foundry.Application/Design/TeamContracts.cs`, `docs/domain/event-model/repository-contracts/README.md` |
| Source primaire et secondaire | `.foundry/config.yaml` de l'équipe | Dossier d'équipe, en lecture seule | `src/Foundry.Application/ContractAudits/ListContractSources/` |
| Résultat d'audit | Lancé par une personne (« Run audit », `foundry audit`), avec les règles de l'équipe | `<équipe>/audits.json`, dernier audit par contrat, daté (`ContractAudited.AuditedAt`) | `src/Foundry.Infrastructure/ContractAudits/FileContractAudits.cs`, `src/Foundry.Domain/Contract/ValueObjects/ContractAudited.cs` |
| Décisions de revue | Chaque acceptation, rejet ou PR ouverte, avec relecteur et date | `<équipe>/decisions.jsonl`, ajout seul | `src/Foundry.Infrastructure/Proposal/FileDecisionJournal.cs`, `src/Foundry.Domain/Proposal/ValueObjects/DecidedItem.cs` |
| Propositions (exemples, technique, provenance des valeurs) | Génération | `<équipe>/proposals/*.json`, **oubliées après la rétention** (7 jours par défaut) | `src/Foundry.Infrastructure/Proposal/FileProposalStore.cs`, `docs/architecture/deployment.md` § Storage |
| Trafic reçu (OTLP, HAR) | Collector de l'équipe, jeton d'équipe | **Mémoire de la réplique** qui l'a reçu, rétention 1 à 30 jours | `src/Foundry.Infrastructure/Traffic/InMemoryExchangeLog.cs`, `docs/architecture/traffic.md` |
| Écarts au champ près, couverture des opérations | Calculés à la demande sur ce trafic | Nulle part | `src/Foundry.Application/Design/ListFieldDivergences/`, `src/Foundry.Application/Design/MeasureContractCoverage/` |
| Décisions sur les écarts, motifs de chemin | Une personne de l'équipe | `divergence-decisions.jsonl`, `path-decisions.jsonl` | `src/Foundry.Infrastructure/Design/FileDivergenceDecisionJournal.cs`, `src/Foundry.Infrastructure/Design/FilePathDecisionJournal.cs` |
| Flux sans contrat, contrat déduit | Trafic d'un flux non rattaché | Aperçu en mémoire 15 minutes, puis téléchargé | `src/Foundry.Application/Design/BindTrafficFlows/`, `src/Foundry.Infrastructure/Proposal/InMemoryPreviewedTrafficContracts.cs` |
| Identité, équipes | Jeton OIDC, revendication `groups` ; en-tête `Foundry-Team-Space` | Aucun stockage | `src/Foundry.Infrastructure/Security/ClaimsUserAuthorization.cs`, `src/Foundry.Api/Security/CallerTeamSpace.cs` |

Deux règles de la phase 1 pèsent sur tout le reste :

- **Foundry ne fait que lire Microcks**, avec un compte de service en lecture seule (`src/Foundry.Infrastructure/Microcks/MicrocksServiceAccount.cs`, [ARCHITECTURE.md](../../ARCHITECTURE.md) § Entry points). Microcks ne déclenche rien dans Foundry ([PRD de la phase 1](../PRD.md) §4, principe 5).
- **Un cas d'usage agit pour une seule équipe** ; le contenu d'une autre équipe est indiscernable d'un contenu absent ([context-map.md](../architecture/context-map.md) § Team spaces and identity). L'audit d'une API n'est visible que de son équipe ([api-ownership](../domain/event-model/api-ownership/README.md)).

## 3. Indicateur par indicateur

Légende de l'état : **existe** (réutilisable tel quel), **partiel** (calculé, mais pas sous la bonne forme), **manque**.

| Indicateur (exigence) | Source de vérité | Calcul | État | Fraîcheur, déclencheur | Coût, risque |
|---|---|---|---|---|---|
| Équipe propriétaire (P1.2) | Importeurs Microcks + liaisons de dépôts | `ListImportedApis` : équipe(s), commune, inconnue | Existe | Microcks réimporte aux heures paires : relecture planifiée toutes les 10 à 15 min | Lecture complète de Microcks à chaque passe ; un propriétaire inconnu doit s'afficher comme tel, jamais comme « commune » |
| Version (P1.2) | Service Microcks (nom, version) ; `info.version` pour un contrat git | Lu tel quel | Existe | Même passe | Deux versions d'une API sont deux services : le catalogue regroupe par nom |
| Protocole (P1.1) | Type du service Microcks | Aujourd'hui seuls les services REST sont lus | Manque pour événements et GraphQL | Même passe | La maquette montre événements et GraphQL : hors de ce que Foundry lit (contrats OpenAPI seulement) |
| Résultat d'audit (P1.2) | `audits.json` de l'équipe propriétaire | Erreurs et avertissements du dernier audit | Partiel | Aujourd'hui à la main. Cible : audit automatique à chaque contrat changé (empreinte du contenu) | Audit déterministe et local, peu coûteux. Mais il dépend des règles de l'équipe : pour une API commune, quel jeu de règles ? Voir Q2 |
| Écarts contrat / trafic (P1.1, P1.2) | Trafic de l'équipe qui possède le flux | `ListFieldDivergences`, classés cassants ou non | Partiel | En continu côté réception ; agrégat compté toutes les 10 min | Trafic en mémoire par réplique : perdu au redémarrage, différent d'une réplique à l'autre. Il faut persister des **comptes**, jamais des valeurs (NFR-P02) |
| Opérations observées (fiche de l'API) | Même trafic | `MeasureContractCoverage` | Partiel | Même agrégat | Même risque. « Non observée » n'est jamais une alerte (phase 1, E2.10) |
| Vu dans le trafic, par champ (P1.3) | Même trafic | Nombre d'appels où le champ est présent, par opération | Partiel : les écarts donnent des proportions, pas un compte par champ | Même agrégat | Compter les champs coûte un parcours des corps ; à borner comme le reste de la réception |
| Exemples vérifiés, relus (P1.4) | `decisions.jsonl` (relecteur, date, opération, nom d'exemple) | Accepté par une personne, puis livré par PR | Partiel | Événementiel : à chaque décision et PR ouverte | Le journal ne porte **pas l'API** : seule la proposition la porte, et elle est oubliée après la rétention. Il faut un journal des exemples livrés avec l'API |
| Exemples rejoués dans Microcks (P1.4) | Microcks : exemples importés et résultats de ses tests | Jointure API, opération, nom d'exemple | Manque | Lecture planifiée | Foundry ne lit aujourd'hui ni les exemples ni les tests de Microcks. Lecture seule possible, sans rien lancer (phase 1, principe 7) |
| Technique, provenance des valeurs (P1.4) | Proposition (origine de chaque valeur, algorithme) | Recopiée au moment de la livraison | Partiel | Événementiel | Perdue avec la proposition : à figer dans la projection lors de la PR |
| Date de dernière vérification (NFR-P03) | Chaque indicateur porte sa date | Plus ancienne date des indicateurs affichés | Partiel : l'audit est daté, le reste non | À chaque passe | Sans date par indicateur, impossible de signaler l'ancien |
| Consommateurs (P3.3, maquette) | Trafic | Appelants d'une opération | Manque | Agrégat | Un échange garde le service **appelé** (`service.name`, hôte), pas l'appelant. Il faut un attribut client (spans clients, ou en-tête déclaré) |
| API sans contrat, contrat proposé (P1.7) | Flux non rattachés à un contrat | `BindTrafficFlows` liste les flux sans contrat | Partiel | Agrégat | L'état « contrat proposé » n'existe pas : l'aperçu vit 15 min en mémoire. Il faut une proposition de contrat persistée et revue |
| Adresse du mock (P1.5) | Microcks : URL de base + nom et version du service | Formée par le portail | Manque, simple | Même passe | Aucun |
| Recherche API, opérations, champs (P1.6) | La projection | Index | Manque | Reconstruit à chaque changement de projection | Voir § 7 |
| Fiabilité du catalogue (maquette) | La projection | Comptes sur les documents | Manque, simple | À chaque passe | « Agents connectés » relève de P2 |

Une tension avec la phase 1 : son principe 7 interdit à Foundry de rendre un **verdict ou score de conformité**. Une première maquette disait « Conforme au trafic » ; elle affiche désormais « 0 écart contrat / trafic », daté. Le catalogue doit écrire un fait daté (« aucun écart sur 1 284 appels, vu il y a 2 h ») plutôt qu'un verdict.

## 4. Identité et rattachement des personnes aux équipes

- **Interne.** Le jeton OIDC suffit : `groups` donne les équipes (`CallerTeamSpace`). Le portail est en lecture : il n'a pas besoin de choisir une seule équipe. « Mes API » est l'union des équipes de la personne ; le groupe d'administration n'en est jamais une.
- **Équipe sans dossier.** Une équipe peut exister dans `groups` sans dossier `.foundry/`. Elle voit le catalogue interne et n'a pas d'API à elle.
- **Agent (P2).** Même jeton que la personne qui l'a connecté, avec l'audience du serveur MCP. Mêmes vues.
- **Partenaire (P6.3).** Identité fédérée de son entreprise. Elle doit venir d'un émetteur ou d'un préfixe distinct (`partner:<entreprise>`), pour qu'un nom de groupe partenaire ne soit jamais pris pour une équipe interne. Un partenaire ne lit que la vue de son entreprise.

## 5. Règles de visibilité

| Donnée | Équipe propriétaire | Autre équipe interne | Partenaire ouvert |
|---|---|---|---|
| Contrat en vigueur | oui | oui | partie ouverte seulement (P6.2) |
| Exemples relus et livrés | oui | oui | ouverts seulement |
| Comptes (exemples, appels, opérations observées) | oui | oui | non (P6.7 : pas de trafic) |
| Écarts : règle, champ, classement, proportion | oui | oui, sans valeur observée | non |
| Résumé d'audit (erreurs, avertissements) | oui | oui, à décider (Q1) | non |
| Détail d'audit, corrections proposées | oui | non | non |
| Équipe propriétaire, dépôt | oui | oui | non : ni nom d'équipe, ni dépôt (P6.7) |
| Dictionnaires, mémoire, règles, skills, propositions ouvertes, raisons de rejet | oui | non | non |

La phase 1 dit « seule son équipe voit son audit ». Montrer le résumé d'audit et les écarts aux autres équipes **change cette règle** : c'est une décision du propriétaire produit, pas un détail d'affichage.

La règle d'application : la projection écrit **un document par public**, jamais un document unique filtré à la lecture. La vue interne ne contient pas les données privées ; la vue d'un partenaire ne contient que la partie ouverte. Une API non ouverte n'existe pas dans la vue partenaire, d'où la même réponse qu'une API inexistante (NFR-P07).

## 6. Le mock dédié d'un partenaire dans Microcks

P6.4 et la décision §12 demandent un mock par partenaire, isolé. Deux contraintes de la phase 1 : Foundry ne sert aucun mock, et Foundry n'écrit rien dans Microcks.

Ce qu'il faut savoir de Microcks avec authentification (à confirmer sur l'instance cible) : l'authentification protège l'interface et l'API d'administration. Les points d'appel des mocks restent en général ouverts. La clé du partenaire doit donc être contrôlée **devant** Microcks, par la passerelle d'entrée de la plateforme, jamais par Foundry.

| Voie | Comment | Pour | Contre |
|---|---|---|---|
| A. Instance Microcks partenaires, alimentée par git | Foundry génère la partie ouverte (contrat filtré, exemples ouverts) dans un dépôt « bac à sable », sous un nom propre au partenaire (`acme-payments--banque-x`). Un importeur Microcks lit ce dépôt | Foundry reste en lecture seule sur Microcks ; tout passe par PR, tracé | Délai de l'importeur ; P6.4 veut une clé « sans attente » : la fusion doit être automatique (règle d'équipe existante) |
| B. Foundry importe lui-même | Un second client Microcks, à droits d'écriture limités, téléverse les artefacts du partenaire | Immédiat | Contredit la phase 1 (Foundry n'enregistre rien dans Microcks) : décision à prendre ; un secret de plus |
| C. Une instance Microcks par partenaire | La plateforme déploie une instance par entreprise | Isolation la plus forte | Coût et exploitation par partenaire : peu compatible avec un service hébergé sans geste manuel |

Dans les trois cas : clé limitée à des API et des droits, expirante, journalisée, débit limité à la passerelle (P6.6, P6.8). Les noms de services propres au partenaire évitent qu'un partenaire devine l'adresse d'un autre.

## 7. Projection de lecture et recherche

```mermaid
flowchart LR
  MK[(Microcks<br/>services, importeurs,<br/>exemples, tests)]
  GIT[(Dépôts liés)]
  DIR[(Répertoire partagé<br/>audits, décisions,<br/>exemples livrés)]
  TR[Réceptions de trafic<br/>chaque réplique]
  AG[Agrégats de trafic<br/>comptes seulement]
  PJ[Projecteur<br/>une réplique à la fois]
  RM[(Projection catalogue<br/>vue interne<br/>vue par partenaire)]
  IX[Index de recherche<br/>par vue, en mémoire]
  UI[Portail HTML<br/>Markdown, MCP]
  MK -->|lecture planifiée| PJ
  GIT -->|empreinte du contrat| PJ
  DIR -->|nouvelles lignes| PJ
  TR -->|toutes les 10 min| AG --> PJ
  PJ -->|audit auto si contrat changé| DIR
  PJ --> RM --> IX --> UI
  RM --> UI
```

**Principes, dans l'esprit SaaS demandé.**

- **Aucune étape par équipe.** Une équipe liée à un dépôt voit ses API apparaître au catalogue à la passe suivante. L'audit tourne seul dès qu'un contrat change. Pas de bouton « publier » pour exister au catalogue.
- **Rafraîchissement en arrière-plan.** Un service d'arrière-plan, sur le modèle de la purge des propositions (`src/Foundry.Api/Proposals/ExpiredProposalsPurge.cs`, minuterie périodique). Une seule réplique projette à la fois, par un verrou de fichier comme `audits.lock`. Les pages ne déclenchent jamais une lecture de Microcks.
- **Multi-locataire.** Chaque document porte sa clé de public (`interne`, `partenaire:<entreprise>`) et, pour les parties privées, son équipe. Si le service doit un jour héberger plusieurs entreprises clientes, la clé d'organisation s'ajoute en tête (Q6).
- **Incrémental.** Une empreinte par contrat, par fichier de journal lu (position) et par agrégat de trafic : une passe sans changement ne réécrit rien.
- **Panne tolérée.** Microcks absent : la projection garde la dernière passe, marquée « ancienne » au-delà du seuil (NFR-P03), comme la liste d'audit le fait déjà.

**Ce qu'il faut ajouter au cœur, et pas seulement au portail.**

1. Un journal des **exemples livrés** par équipe : API, version, opération, nom d'exemple, technique, provenance, relecteur, date, adresse de la PR. Écrit à l'ouverture de la PR, il survit à l'oubli de la proposition.
2. Des **agrégats de trafic** persistés par équipe et par API : appels par opération, présence par champ, écarts par règle, fenêtre observée. Comptes seuls. Chaque réplique écrit les siens ; le projecteur les additionne.
3. Une **lecture des exemples et tests Microcks**, en `GET` seulement, par le même compte de service.
4. Une **proposition de contrat** persistée pour un flux sans contrat, au lieu de l'aperçu de 15 minutes.

**Recherche, compatible Native AOT.** Toute dépendance nouvelle passe d'abord par `tests/Foundry.AotCheck` ([aot-dependencies.md](../architecture/aot-dependencies.md)).

| Option | Pour | Contre |
|---|---|---|
| Index inversé écrit à la main, en mémoire, par vue | Aucune dépendance ; quelques milliers d'API, opérations et champs tiennent en mémoire ; reconstruit en secondes | Pas de tolérance aux fautes de frappe sans effort ; à écrire et tester |
| SQLite local avec index plein texte, reconstruit par réplique | Requêtes riches, classement | Bibliothèque native à faire passer le contrôle AOT ; jamais sur le volume partagé (verrous de fichiers peu sûrs en réseau) |
| PostgreSQL avec recherche plein texte | Partagé, transactionnel, filtres par locataire au niveau des lignes | Un système de plus à exploiter ; client à valider en AOT |

Une bibliothèque de recherche fondée sur la réflexion est à écarter : elle casse en Native AOT.

## 8. Options

| | 1. Calcul à la volée | 2. Projection sur fichiers partagés | 3. Projection dans PostgreSQL |
|---|---|---|---|
| Principe | Le portail appelle les cas d'usage existants à chaque page | Projecteur en arrière-plan, un document JSON par API et par public, index en mémoire | Même projecteur, tables par locataire, recherche plein texte |
| Pour | Rien de nouveau à stocker | Même stockage que l'existant (`docs/architecture/deployment.md` § Storage) ; aucune dépendance ; rapide à livrer | Vrai service hébergé ; montée en charge ; une seule source pour toutes les répliques |
| Contre | Lent (lecture complète de Microcks par page) ; cas d'usage limités à une équipe, donc pas de vue transverse ; trafic différent selon la réplique | Volume partagé à accès multiple ; au-delà de quelques milliers d'API, à revoir | Nouvelle dépendance, migrations, sauvegardes ; essai AOT obligatoire |
| Visibilité | Difficile : filtrage à chaque appel | Un document par public, pas de filtrage à la lecture | Idem, plus filtrage par ligne |
| SaaS | Non | Oui pour une entreprise par instance | Oui, y compris plusieurs entreprises |

## 9. Recommandation

**Option 2, derrière un port.** Un port `ICatalogueStore` dans l'application, une implémentation sur fichiers dans l'infrastructure. L'option 3 remplace l'implémentation le jour où le multi-entreprise se confirme, sans toucher au projecteur ni au portail.

- Le projecteur vit dans `Foundry.Api` comme service d'arrière-plan ; la logique de projection est un cas d'usage, testable en Gherkin comme le reste.
- La projection est un **nouveau contexte en lecture** (« Catalogue »), aval de Test design, Contract governance, Proposal and decision et Traffic observation, par leurs contrats publiés. Il ne modifie rien.
- Pour le mock partenaire : voie A (git + importeur), avec fusion automatique de la règle d'équipe. Elle garde Foundry en lecture seule sur Microcks.
- Les données manquantes (exemples livrés, agrégats de trafic, lecture Microcks, contrat proposé) sont des évolutions de la phase 1, à porter par leurs contextes.

### Stockage retenu (2026-12-10)

Décidé par le propriétaire produit : un modèle **hybride**. Ce qu'un humain rédige et que Microcks consomme reste hors de la base, dans git ; tout le reste va en base, dans **SQLite**, ou reste en fichiers sur le volume partagé comme aujourd'hui. Pas de base serveur pour l'instant.

```mermaid
flowchart LR
  subgraph GIT[Dépôts git : rédigé par des humains, relu en PR]
    C[Contrats, exemples,<br/>règles de génération,<br/>pages Markdown, réglages d'équipe]
  end
  MK[(Microcks<br/>importeur)]
  subgraph F[Foundry]
    API[Foundry.Api]
    SQ[(SQLite<br/>catalogue, comptes de trafic,<br/>audits, décisions, propositions,<br/>applications et clés partenaires)]
  end
  C -->|importe| MK
  C -->|lit| API
  MK -->|lit, GET| API
  API <-->|repositories| SQ
  API <-->|ou mode fichiers| VOL[(Volume partagé<br/>JSON / JSONL)]
  API -->|PR| C
```

- **Frontière** : un contenu va dans git s'il est écrit ou relu par un humain et lu par Microcks ou par une équipe dans son dépôt. Le reste est produit par Foundry, change souvent et n'est jamais commité.
- **Deux modes de stockage, un même port** : le mode fichiers actuel sur le volume partagé reste disponible, et SQLite s'y ajoute. L'instance choisit son mode par configuration ; chaque repository a les deux adaptateurs, joués par les mêmes tests d'infrastructure.
- **Accès aux données** : Microsoft.Data.Sqlite et Dapper.AOT, dans l'infrastructure, derrière les repositories du domaine. Les deux passent l'essai Native AOT sans avertissement ([aot-dependencies.md](../architecture/aot-dependencies.md)).
- **EF Core écarté** : en Native AOT, il fonctionne avec des requêtes précompilées mais émet des avertissements de trimming, refuse les migrations et les requêtes composées dynamiquement, et reste classé expérimental, déconseillé en production.
- **Un seul écrivain** : SQLite étant la source de l'état, une seule réplique écrit la base, sur un volume dédié. Un fichier SQLite partagé par plusieurs répliques sur un volume réseau est exclu : les verrous de fichiers n'y sont pas fiables et le journal WAL n'y fonctionne pas.
- **Vers PostgreSQL**, le jour où plusieurs répliques doivent écrire : un second adaptateur (Npgsql et Dapper.AOT, sans avertissement Native AOT non plus), un script de schéma par base, les mêmes tests d'infrastructure joués contre les deux. Le domaine, l'application et les Gherkin ne changent pas.

## 10. Premier incrément

**« Catalogue interne REST, sans trafic. »** Une petite équipe, quelques semaines.

- Projecteur planifié toutes les 10 minutes : API REST de Microcks, propriétaire (équipe, commune, inconnue), version, labels, adresse du mock, empreinte du contrat.
- Audit automatique des contrats changés, résumé erreurs et avertissements, daté.
- Journal des exemples livrés (API, opération, nom, relecteur, date, PR) ; compte des exemples **relus et livrés**. « Rejoué dans Microcks » viendra au second incrément, sans être affiché comme acquis avant.
- `GET /api/portal/catalogue` avec filtres « Mes API », « Communes », « Toutes » ; chaque indicateur avec sa date.
- Recherche sur nom d'API, opération et champ, en mémoire.

**Critère de sortie mesurable.** Sur l'instance de recette avec ses vraies API :

- 100 % des API REST importées dans Microcks sont listées avec propriétaire et version, moins de 15 minutes après leur import ;
- chaque indicateur affiché porte une date, et une page passe « ancienne » au-delà du seuil ;
- la réponse du catalogue reste sous 300 ms au 95e centile pour 500 API, Microcks arrêté compris ;
- un test d'isolation prouve qu'aucune donnée privée d'une équipe (dictionnaire, mémoire, règle, détail d'audit, raison de rejet) n'apparaît dans la réponse faite à une autre équipe.

Second incrément : agrégats de trafic persistés (écarts, champs vus, opérations observées), lecture des exemples et tests Microcks, état « contrat proposé ».

## 11. Questions ouvertes

| ID | Question | Pourquoi elle compte |
|---|---|---|
| Q1 | Les autres équipes voient-elles le résumé d'audit et les écarts d'une API ? La phase 1 les réserve à l'équipe propriétaire. Tranchée (PRD §12 : résumé daté visible, détail privé) | Règle d'isolation de la phase 1, P1.2 |
| Q2 | Quel jeu de règles pour l'audit affiché : celui de l'équipe propriétaire, ou un jeu commun à l'entreprise ? Et pour une API commune ? | Deux équipes obtiennent aujourd'hui deux audits différents du même contrat |
| Q3 | « Vérifié » exige-t-il la fusion de la PR, l'import dans Microcks et un test Microcks réussi, ou la relecture suffit-elle au départ ? | Définit le compte « exemples vérifiés » |
| Q4 | Un exemple accepté par la règle automatique de l'équipe compte-t-il comme « relu » ? | Principe 1 du portail : la preuve affichée doit être honnête |
| Q5 | D'où viennent les consommateurs : spans clients, attribut d'appelant, en-tête déclaré ? Tranchée (PRD §12) | Aucun échange ne garde l'appelant aujourd'hui (P3.3) |
| Q6 | « SaaS » veut-il dire une entreprise par instance hébergée, ou plusieurs entreprises sur une instance ? | Choix entre options 2 et 3 |
| Q7 | Mock partenaire : Foundry peut-il écrire dans Microcks (voie B), ou tout passe-t-il par git (voie A) ? Tranchée (PRD §12 : voie A, git) | Règle de la phase 1, délai « sans attente » de P6.4 |
| Q8 | Événements et GraphQL entrent-ils dans P1, alors que Foundry ne lit que des contrats OpenAPI REST ? | La maquette les montre |
| Q9 | Le trafic doit-il quitter la mémoire de la réplique (agrégats seulement), ou l'affinité de session reste-t-elle la règle ? | Fiabilité des comptes, NFR-P02 |
