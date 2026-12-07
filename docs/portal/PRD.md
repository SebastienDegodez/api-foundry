# API Foundry, phase 2 : le portail de vos API — Product Requirements Document

| | |
|---|---|
| Statut | **Brouillon** : à façonner par le propriétaire produit avant tout découpage en épics |
| Date | 2026-12-07 |
| Rapport au PRD existant | Complète `docs/PRD.md` sans le modifier. Ce document décrit la phase 2 ; le PRD existant reste la référence de la phase 1 |
| Maquettes | Toutes les maquettes de ce document sont des maquettes : rien de ce qu'elles montrent n'existe encore |

## 1. Résumé

La phase 1 fabrique, à côté de Microcks, des contrats audités, des exemples conçus et relus, des écarts avec le trafic et des workflows. Ce savoir reste aujourd'hui dans les espaces d'équipe et dans les PR.

La phase 2 l'ouvre à ceux qui **consomment** les API, dans l'entreprise et chez ses **partenaires** : un **portail** où chaque API a son contrat en vigueur, ses exemples vérifiés, son mock prêt à l'emploi, ses changements et son équipe responsable. Le même contenu est servi aux **agents IA** (serveur MCP, contexte Markdown) et outillé pour les **développeurs** (SDK typés et CLI générés depuis le contrat vérifié, aide à la migration entre versions).

Ce que le portail apporte et qu'on ne trouve pas ailleurs : tout ce qu'il affiche est **vérifié** (rejoué dans Microcks, confronté au trafic de recette, relu par l'équipe), et chaque essai se fait **d'abord contre un mock réaliste**, sans risque.

```mermaid
flowchart LR
  subgraph P1[Phase 1 : produire]
    C[Contrats audités]
    E[Exemples relus]
    T[Écarts trafic]
    W[Workflows]
  end
  subgraph P2[Phase 2 : servir]
    PO[Portail<br/>catalogue, opérations, changements]
    AG[Agents IA<br/>MCP, Markdown]
    SDK[SDK typés]
    CLI[CLI]
  end
  M[(Microcks<br/>mocks)]
  P1 --> PO
  P1 --> AG
  P1 --> SDK
  P1 --> CLI
  M --- PO
  M --- SDK
  M --- CLI
  M --- AG
```

## 2. Problème et valeur

**Problème.**

- Un développeur qui consomme une API qu'il ne connaît pas cherche le bon contrat, des exemples crédibles, une adresse où essayer et la personne à qui parler. Il trouve souvent une page de wiki périmée et des exemples d'une ligne.
- Un agent IA qui code contre une API qu'il ne connaît pas **devine** : un champ, une valeur d'énumération, une erreur. Ses tests passent contre ses propres suppositions.
- Un changement cassant se découvre en recette, voire plus tard. Le consommateur ne sait ni ce qui casse chez lui, ni comment migrer.
- Les SDK écrits à la main dérivent du contrat ; ceux générés sans vérification sont typés mais pas éprouvés.

**Valeur visée.**

- Un seul endroit, lisible par un humain et par un agent, où chaque information est vérifiée et datée.
- Un mock réaliste disponible pour chaque API dès que son contrat existe : on code et on teste sans attendre le service.
- Des SDK et une CLI générés depuis le contrat vérifié, rejoués avec les exemples contre le mock avant publication.
- Une migration guidée : ce qui casse, rejoué sur des données réelles, et les appels à corriger dans le code du consommateur.

**Mesures de succès** (cibles à fixer avec les équipes pilotes) :

- délai entre la découverte d'une API dans le portail et un premier appel réussi (mock puis recette) ;
- part des API du catalogue avec propriétaire, exemples vérifiés et mock ;
- part des changements cassants dont les consommateurs ont été prévenus avant la fusion ;
- nombre de propositions de contrat venues d'agents et acceptées par l'équipe propriétaire.

## 3. Utilisateurs

| Rôle | Ce qu'il fait avec le portail | Persona |
|---|---|---|
| Développeur consommateur | Trouve une API, lit ses opérations et exemples, essaie sur le mock, installe le SDK, migre | Karim, développeur du service checkout |
| Agent IA de code | Interroge le catalogue, récupère contrat, exemples et mock, propose une évolution de contrat | L'agent de Karim |
| Équipe propriétaire | Publie son API, relit les propositions, annonce un changement, suit qui a migré | Inès, propriétaire de l'API paiements |
| QA | Retrouve les exemples par technique, s'en sert pour ses scénarios | Claire, QA de l'équipe paiements |
| Partenaire externe | Intègre les API ouvertes à son entreprise, essaie sur le bac à sable, demande un accès à la recette, outille ses agents | Léa, développeuse chez un partenaire bancaire |
| Plateforme | Ouvre le portail, règle les droits, branche les registres de paquets, accueille les partenaires | Nadia, ingénieure plateforme |

## 4. Principes

Les principes de la phase 1 restent vrais. La phase 2 en ajoute :

1. **Rien de non vérifié.** Chaque élément affiché porte sa preuve : rejoué dans Microcks, confronté au trafic, relu par telle équipe, à telle date. Ce qui n'est pas vérifié est signalé comme tel.
2. **Le mock d'abord.** Tout essai (page d'opération, SDK, CLI, agent) vise le mock Microcks par défaut. Viser un environnement réel est un choix explicite.
3. **Un contenu, plusieurs lecteurs.** La page HTML, le Markdown, le serveur MCP, le SDK et la CLI sortent du même contrat et des mêmes exemples. Aucun ne dit autre chose que les autres.
4. **Lecture pour les agents, proposition pour l'écriture.** Un agent lit avec les droits de son équipe. Sa seule écriture est une proposition, relue par l'équipe propriétaire comme toute autre.
5. **Droits de l'équipe.** Le portail montre ce que l'équipe de l'utilisateur peut voir, selon les règles de propriété de la phase 1 (API de l'équipe, API communes).
6. **Microcks sert, Foundry publie.** Microcks sert les mocks ; Foundry ne sert aucune réponse simulée lui-même.
7. **La sécurité avant tout pour l'externe.** Rien n'est ouvert à un partenaire par défaut : chaque API est ouverte explicitement par son équipe propriétaire, à une entreprise nommée. Un partenaire ne voit ni trafic, ni contexte d'équipe, ni nom interne. Ses clés sont limitées, expirantes, révocables et jamais exposées à un agent.
8. **Les bons outils pour les partenaires.** Un partenaire reçoit les mêmes outils qu'une équipe interne (SDK, CLI, MCP, Markdown), générés depuis la seule partie des contrats qui lui est ouverte.

## 5. Glossaire

| Terme | Définition |
|---|---|
| Portail | Interface de consultation des API, pour humains et agents |
| Catalogue | Liste des API visibles par l'utilisateur, avec leur état de vérification |
| Exemple vérifié | Exemple relu par l'équipe et rejoué avec succès dans Microcks |
| Contexte agent | Représentation Markdown d'une API ou d'une opération (contrat, règles, exemples, mock), lisible par un agent |
| SDK | Bibliothèque cliente typée, générée depuis le contrat vérifié, par langage |
| CLI d'API | Ligne de commande générée depuis les contrats, une commande par opération |
| Guide de migration | Ce qui change entre deux versions d'un contrat et comment adapter un appel, avec un exemple avant / après |
| Rejeu d'impact | Exemples et trafic d'une version rejoués contre le mock de la version suivante |
| Partenaire | Entreprise externe à qui des API sont ouvertes explicitement |
| Bac à sable | Accès d'un partenaire au mock Microcks d'une API, sans données réelles |
| Application partenaire | Ce qu'un partenaire enregistre pour obtenir des clés, par environnement |
| Règles de génération | Fichier à côté du contrat qui règle nommage, regroupement, pagination, authentification et opérations masquées, sans modifier le contrat |

## 6. Exigences par tranche

Chaque tranche est utile seule. L'ordre est une proposition (voir §10, question Q3).

### P1 — Catalogue et pages d'opération

| ID | Exigence |
|---|---|
| P1.1 | Le catalogue liste les API visibles par l'utilisateur, filtrables par « Mes API », « Communes », protocole, état (écarts, sans contrat, contrat proposé) |
| P1.2 | Chaque API montre son équipe, sa version, sa conformité au trafic, le nombre d'exemples vérifiés et le résultat de l'audit, chacun daté |
| P1.3 | Une page d'opération montre champs, types, règles métier, et pour chaque champ ce qui est vu dans le trafic de recette |
| P1.4 | La page montre les exemples vérifiés, nominaux et d'erreur, avec la technique qui les a produits, la provenance des valeurs et qui les a relus |
| P1.5 | La page donne l'adresse du mock Microcks de l'API ; un essai depuis la page vise le mock par défaut |
| P1.6 | Une recherche couvre API, opérations et champs |
| P1.7 | Une API sans contrat, déduite du trafic, apparaît comme telle avec son contrat proposé |

### P2 — Contexte pour les agents

| ID | Exigence |
|---|---|
| P2.1 | Chaque API et chaque opération existe en Markdown, au même contenu que la page |
| P2.2 | Un index du catalogue lisible par un agent (fichier texte à la racine du portail) pointe vers chaque API |
| P2.3 | Un serveur MCP expose le catalogue en outils de lecture : chercher une API, lire une opération, obtenir l'adresse du mock, lire ce que dit le trafic, lire le contexte de l'équipe, obtenir un extrait SDK, lire les changements |
| P2.4 | Une seule écriture : proposer une évolution de contrat, envoyée en revue à l'équipe propriétaire |
| P2.5 | Le serveur MCP applique les droits de l'équipe de l'utilisateur qui l'a connecté |
| P2.6 | La page « Pour les agents » donne l'adresse du serveur, les accès accordés et un bouton qui copie le contexte d'une opération |

### P3 — Changements et migration

| ID | Exigence |
|---|---|
| P3.1 | Chaque nouvelle version de contrat est comparée à la précédente ; chaque changement est classé cassant ou compatible (algorithme de la phase 1) |
| P3.2 | Les exemples vérifiés et le trafic de la version précédente sont rejoués contre le mock de la nouvelle ; le portail montre ce qui échoue |
| P3.3 | Le portail montre qui consomme l'opération touchée (d'après le trafic) et prévient ces équipes avant la fusion |
| P3.4 | Pour chaque changement cassant, un guide de migration est proposé (avant / après, dans le langage du SDK), relu par l'équipe propriétaire avant publication |
| P3.5 | Le portail montre le calendrier : nouvelle version disponible sur le mock, ancienne version servie jusqu'à une date, équipes migrées |

### P4 — SDK typés

| ID | Exigence |
|---|---|
| P4.1 | Un SDK par langage est généré depuis le contrat vérifié, à chaque fusion du contrat |
| P4.2 | Le SDK est idiomatique : noms de méthodes et de groupes lisibles, énumérations et erreurs déclarées typées, authentification, pagination et reprises gérées |
| P4.3 | Les règles de nommage et de regroupement vivent à côté du contrat, sans le modifier |
| P4.4 | Avant publication, les exemples vérifiés sont rejoués avec le SDK contre le mock Microcks ; un échec bloque la publication |
| P4.5 | Un changement cassant du contrat donne une version majeure du SDK ; le journal des changements du SDK est généré |
| P4.6 | La publication passe par une PR relue par l'équipe propriétaire, puis va au registre de paquets configuré |
| P4.7 | Les exemples de code des pages d'opération sont tirés du SDK, avec les valeurs des exemples vérifiés |

### P5 — CLI d'API

| ID | Exigence |
|---|---|
| P5.1 | Une CLI est générée depuis les contrats visibles par l'équipe : une commande par opération, groupées par API |
| P5.2 | Chaque commande vise le mock par défaut ; viser un environnement réel est une option explicite |
| P5.3 | Chaque commande décrit ses entrées, sorties et erreurs en JSON (pour un agent) et sort en JSON ou en tableau |
| P5.4 | La CLI produit, par groupe de commandes, une fiche à donner à un agent |
| P5.5 | Une commande de migration analyse le code du consommateur, liste les appels touchés par un changement cassant et propose les correctifs sans rien appliquer d'office |
| P5.6 | Hors mock, l'écriture est désactivée par défaut |

### P6 — Ouverture aux partenaires

| ID | Exigence |
|---|---|
| P6.1 | Chaque API est interne par défaut ; son équipe propriétaire l'ouvre à une ou plusieurs entreprises partenaires nommées, par une décision tracée |
| P6.2 | L'équipe peut masquer des opérations, des champs ou des exemples aux partenaires ; contenu, SDK, CLI et MCP partenaires sont générés depuis la partie ouverte seulement |
| P6.3 | Un partenaire s'authentifie avec l'identité de son entreprise (fédération) ; ses comptes et leurs droits sont gérés par entreprise |
| P6.4 | Un partenaire enregistre une application et obtient sans attente une clé de bac à sable, qui vise le mock |
| P6.5 | L'accès à la recette est une demande, accordée ou refusée par l'équipe propriétaire ; la production reste hors du portail |
| P6.6 | Les clés sont limitées à des API et des droits, expirent, se révoquent ; le serveur MCP partenaire utilise un jeton délégué, jamais la clé |
| P6.7 | Le portail partenaire n'expose ni trafic, ni dictionnaires, ni mémoire, ni règles d'équipe, ni noms de dépôts ou d'équipes internes |
| P6.8 | Chaque accès et chaque appel au bac à sable sont journalisés, visibles par le partenaire pour les siens et par l'équipe propriétaire ; le débit est limité |
| P6.9 | Un partenaire est prévenu d'un changement cassant sur une API qui lui est ouverte, avec le guide de migration |

## 7. Exigences transverses

| ID | Exigence |
|---|---|
| NFR-P01 | Le portail fonctionne en autonome, avec la langue et le thème clair / sombre de l'identité API Foundry |
| NFR-P02 | Aucune donnée de trafic brute n'est exposée : le portail montre des comptes et des valeurs déjà relues |
| NFR-P03 | Toute page affiche la date de sa dernière vérification ; au-delà d'un seuil, elle est signalée comme ancienne |
| NFR-P04 | Le serveur MCP et la CLI n'exposent jamais un secret d'accès à un environnement réel |
| NFR-P05 | Contenu HTML, Markdown, MCP, SDK et CLI générés depuis la même source : un test vérifie leur cohérence |
| NFR-P06 | Le portail partenaire est une surface exposée à Internet : revue de sécurité (catégories de l'OWASP API Top 10) avant toute ouverture, tests d'isolation entre partenaires et entre partenaire et interne |
| NFR-P07 | Un partenaire ne peut ni deviner ni énumérer une API qui ne lui est pas ouverte : même réponse qu'une API inexistante |
| NFR-P08 | Les secrets (clés partenaires, jetons de publication des registres) ne sont jamais stockés en clair ni affichés après leur création |

## 8. Génération des SDK : proposition

La génération de SDK depuis un contrat OpenAPI suit aujourd'hui un chemin bien établi. Ce que Foundry apporte n'est pas le générateur, c'est ce qui l'entoure : un contrat vérifié en entrée, des exemples réels pour tester et documenter, un mock pour rejouer.

```mermaid
flowchart LR
  C[Contrat vérifié] --> R[Règles de génération<br/>nommage, pagination,<br/>auth, masquage partenaire]
  R --> I[Modèle intermédiaire<br/>commun à tous les langages]
  I --> G1[.NET]
  I --> G2[Python]
  I --> G3[Java]
  G1 & G2 & G3 --> V[Rejeu des exemples vérifiés<br/>contre le mock Microcks]
  V --> D[Diff du contrat<br/>version majeure si cassant<br/>journal des changements]
  D --> PR[PR relue par l'équipe]
  PR --> REG[Registre interne<br/>ou public pour les partenaires]
```

**Ce qu'un SDK doit savoir faire** (attendu par les développeurs) : méthodes nommées par domaine (`client.Payments.RefundAsync`), modèles typés, énumérations et erreurs déclarées typées, énumérations tolérantes aux nouvelles valeurs (un serveur plus récent ne casse pas un client plus ancien), authentification (clé, OAuth avec renouvellement), pagination automatique, reprises avec délai croissant et clé d'idempotence, délais d'attente, code ajouté à la main préservé à la régénération.

**Trois options pour le générateur :**

| Option | Ce que c'est | Pour | Contre |
|---|---|---|---|
| A. Générateurs libres existants | Brancher des générateurs open source par langage, pilotés par nos règles de génération | Rapide ; beaucoup de langages | Qualité inégale selon le langage ; nommage moins idiomatique ; dépendance à des projets tiers |
| B. Générateur maison | Notre modèle intermédiaire et un générateur par langage, écrits dans ce dépôt | SDK idiomatiques, maîtrisés de bout en bout | Coût élevé ; un générateur à maintenir par langage |
| C. Hybride | Commencer par A sur un langage, garder nos règles, notre modèle intermédiaire et nos vérifications ; remplacer langage par langage par B quand la qualité ne suffit pas | Valeur tôt, sans enfermement ; on apprend avant d'investir | Deux chemins à faire cohabiter un temps |

**Recommandation : C**, en commençant par .NET. La valeur de Foundry est dans les règles, les exemples et la vérification par le mock ; ce sont eux qu'il faut construire d'abord, et ils restent quand on change de générateur.

**La CLI** suit le même chemin : générée depuis le même modèle intermédiaire, elle appelle le SDK du langage choisi pour la CLI. Elle hérite ainsi de l'authentification, de la pagination et des reprises.



## 9. Hors périmètre

- Servir des mocks ou des réponses simulées : rôle de Microcks.
- Une console d'appel vers la production.
- La facturation et les offres commerciales aux partenaires.
- L'accès des partenaires à la production : le portail s'arrête à la recette.
- La rédaction libre de documentation (guides, tutoriels) au-delà de ce que le contrat et les exemples portent (voir Q5).

## 10. Questions ouvertes

| ID | Question | Pourquoi elle compte |
|---|---|---|
| Q1 | « Aider les développeurs dans la transition » : (A) d'une version d'API à la suivante, (B) d'un appel écrit à la main à un SDK, (C) vers le développement avec des agents ? Plusieurs possibles | Dimensionne P3, P4 et P5.5 |
| Q3 | Ordre des tranches : catalogue et agents d'abord (P1, P2), puis changements, puis SDK et CLI ? | Premier épic |
| Q4 | Langages des premiers SDK : .NET, Python, Java ; TypeScript aussi ? | Coût de génération et de tests |
| Q5 | Le portail accueille-t-il des pages libres écrites par les équipes (guides) ? | Éditeur, revue, versionnement |
| Q6 | CLI : un binaire par API, ou une CLI unique qui découvre les API du catalogue ? | Distribution et droits |
| Q7 | Où vit le portail : dans Foundry autonome, intégré à Microcks, ou application séparée sous la même marque ? | Déploiement et identité |
| Q8 | Publication des SDK : Foundry publie dans le registre, ou ouvre une PR dans un dépôt SDK que l'équipe publie ? | Responsabilité et secrets |
| Q9 | Générateur de SDK : option C recommandée (§8) ; d'accord ? | Coût et qualité des SDK |
| Q10 | Un partenaire peut-il proposer une évolution de contrat (lui ou son agent), ou lecture seule ? | Surface d'écriture exposée à l'externe |
| Q11 | Le bac à sable partenaire réutilise-t-il le mock interne, ou un mock dédié par partenaire ? | Isolation des données entre partenaires |

## 11. Risques

| Risque | Parade |
|---|---|
| Le portail affiche une information périmée | Date de vérification partout, signalement au-delà d'un seuil (NFR-P03) |
| SDK générés peu idiomatiques, rejetés par les développeurs | Règles de nommage à côté du contrat (P4.3), relecture en PR |
| Coût de maintenance de plusieurs générateurs de SDK | Peu de langages au départ (Q4), tests par rejeu des exemples |
| Un agent écrit là où il ne devrait pas | Lecture seule, proposition en revue, mock par défaut (P2.4, P5.6) |
| Fuite de données de recette par le portail | Comptes et valeurs relues seulement (NFR-P02) |
| Un partenaire voit ce qui ne lui est pas destiné | Fermé par défaut, ouverture explicite par API et par entreprise, tests d'isolation, revue de sécurité (P6.1, NFR-P06, NFR-P07) |
| Une clé partenaire fuit | Clés limitées, expirantes, révocables, bac à sable sans données réelles, journal (P6.6, P6.8) |
| Le générateur libre choisi stagne ou produit un SDK médiocre | Option C : nos règles et notre modèle intermédiaire restent, le générateur se remplace par langage |

## 12. Décisions

| Sujet | Décision |
|---|---|
| Partenaires externes (2026-12-07) | Le portail peut être ouvert à des partenaires, avec les bons outils et la sécurité avant tout (P6) |

## 13. Maquettes

### Catalogue

Chaque API avec son équipe, sa version, sa conformité au trafic, ses exemples vérifiés et son audit ; à droite, les changements récents et la fiabilité du catalogue. Couvre P1.1, P1.2, P1.7.

<img src="../readme/portal-catalogue.png" alt="Maquette du catalogue des API" width="880">

### Page d'opération

Corps de la requête avec ce qui est vu dans le trafic, exemples vérifiés rejoués dans Microcks, fiche de l'API, adresse du mock et contexte à copier pour un agent. Couvre P1.3 à P1.5, P2.6.

<img src="../readme/portal-api.png" alt="Maquette d'une page d'opération" width="880">

### Connecter un agent

Adresse du serveur MCP, accès de l'équipe, outils exposés et une session d'agent qui propose une évolution de contrat plutôt que d'inventer. Couvre P2.3 à P2.6.

<img src="../readme/portal-agents.png" alt="Maquette de la page Pour les agents" width="880">

### SDK d'une API

SDK par langage, appel typé, provenance et vérifications avant publication. Couvre P4.

<img src="../readme/portal-sdk.png" alt="Maquette de l'onglet SDK d'une API" width="880">

### Changements et migration

Un changement cassant rejoué sur les exemples et le trafic, les consommateurs touchés, un guide avant / après et la commande de migration. Couvre P3 et P5.5.

<img src="maquettes/portal-changes.png" alt="Maquette de la page Changements d'une API avec guide de migration" width="880">

### CLI d'API

La même opération au terminal : sur le mock, en erreur déclarée, décrite en JSON pour un agent, puis sur la recette. Couvre P5.

<img src="maquettes/portal-cli.png" alt="Maquette de la CLI générée depuis les contrats" width="880">

### Portail partenaires

Un partenaire ne voit que les API ouvertes à son entreprise. Bac à sable immédiat sur le mock, recette sur accord de l'équipe propriétaire, production hors du portail ; ses outils et la sécurité du portail. Couvre P6.

<img src="maquettes/portal-partners.png" alt="Maquette du portail partenaires : applications, clés par environnement, outils et sécurité" width="880">
