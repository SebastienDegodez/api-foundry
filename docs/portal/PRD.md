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

Chaque tranche est utile seule. Ordre décidé (§12) : P1 et P2, puis P3, puis P4 et P5.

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
| P2.4 | Une seule écriture, réservée aux équipes internes : proposer une évolution de contrat, envoyée en revue à l'équipe propriétaire. Un partenaire est en lecture seule |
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

### P4 — Code client typé (SDK)

Forme décidée (§8, §12) : le code typé est généré à la demande dans le dépôt du consommateur et relu en PR. Un paquet publié reste une option pour plus tard.

| ID | Exigence |
|---|---|
| P4.1 | Le code client typé est généré depuis le contrat vérifié, par langage, et régénérable par une seule commande dès que le contrat change |
| P4.2 | Il est idiomatique : noms de méthodes et de groupes lisibles, énumérations et erreurs déclarées typées ; authentification, pagination, reprises et idempotence fournies par une petite bibliothèque d'exécution commune |
| P4.3 | Les règles de nommage et de regroupement vivent à côté du contrat, sans le modifier |
| P4.4 | Le générateur est éprouvé : pour chaque contrat de référence, le code complet est généré et les exemples vérifiés sont rejoués avec lui contre le mock Microcks ; un échec bloque la livraison. Une génération partielle est extraite d'une génération complète vérifiée |
| P4.5 | Un fichier de verrouillage fixe la version du contrat, celle du générateur et les opérations générées : deux générations identiques donnent le même code |
| P4.6 | Le code généré n'est jamais modifié à la main ; on l'étend à côté (classes partielles, enveloppes). Une régénération ne crée donc pas de conflit |
| P4.7 | Avec le code, un index compact des signatures (Markdown) est produit pour les agents |
| P4.8 | Les textes du contrat (descriptions, exemples) sont échappés dans le code généré : un contrat ne peut pas y injecter de code ni d'instructions pour un agent |
| P4.9 | Les exemples de code des pages d'opération sont tirés du même générateur, avec les valeurs des exemples vérifiés |

### P5 — CLI d'API

| ID | Exigence |
|---|---|
| P5.1 | Une seule CLI, `foundry`, prend l'API en argument (`foundry generate acme-payments …`, `foundry call acme-payments refunds.create …`) ; elle découvre les API et les opérations visibles par l'équipe depuis le catalogue, sans binaire par API |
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
| P6.4 | Un partenaire enregistre une application et obtient sans attente une clé de bac à sable, qui vise un mock dédié à son entreprise, isolé du mock interne et des autres partenaires |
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

## 8. SDK et transition : analyse

### Les trois transitions

Le portail et ses outils accompagnent trois transitions, toutes visées :

| | Transition | Ce dont le développeur ou l'agent a besoin |
|---|---|---|
| A | D'une version d'API à la suivante | Savoir ce qui casse chez lui, et corriger ses appels |
| B | D'appels écrits à la main à du code typé | Un client typé, à jour, qu'il n'écrit pas |
| C | Vers le développement avec des agents | Découvrir l'API, un schéma restreint aux opérations utiles, un mock, et un typage qui l'empêche d'inventer |

L'idée de départ : quand une API change, régénérer le code client par une commande fait gagner l'agent (moins de jetons, moins de suppositions). L'analyse la précise : régénérer ne coûte presque rien ; ce qui coûte, c'est de corriger les appels du consommateur. L'agent gagne surtout grâce au **retour du compilateur** sur le code régénéré et à un **index compact des signatures**, pas grâce à un paquet dont il ne voit pas le source.

### Cinq formes possibles

| Critère | 1. Paquet publié | 2. Généré à la volée pour l'agent | 3. Paquet + à la volée | 4. Généré dans le dépôt, relu en PR | 5. Pas de SDK : CLI et MCP avec schéma |
|---|---|---|---|---|---|
| Développeur humain (B) | + | − | + | ~ | − |
| Agent : jetons | − lit le paquet ou devine | + opérations utiles seulement | + | + | + |
| Agent : retour du compilateur | + | + | + | + | − |
| Reproductible | + version figée | − sans verrou | − deux chemins | + diff dans le dépôt | ~ |
| Dérive code / contrat visible | + par la version | − silencieuse | − | + en PR | − |
| Migration (A) | + version majeure, erreurs de compilation | ~ | ~ | + diff exact et erreurs de compilation | − |
| Vérifié avant livraison | + | − sous-ensemble non rejoué | ~ | ~ si le générateur est éprouvé | + |
| Sécurité partenaires | − registre public : API énumérable, impossible à dépublier | ~ | − | + rien n'est publié | + |
| Hors ligne, réseau isolé | + miroir | − Foundry doit être joignable | − | + | − |
| Coût de maintenance | − paquet × langage × version × partenaire | ~ | − − | + | + |

Légende : + favorable, − défavorable, ~ dépend.

### Recommandation

**Retenue : la forme 4 au cœur, la génération à la volée comme simple commande qui la produit.**

```mermaid
flowchart LR
  A[Agent ou développeur] -->|foundry generate --ops ...| G[Générateur]
  C[Contrat vérifié<br/>+ règles de génération] --> G
  G --> F[Code typé des seules<br/>opérations utiles]
  G --> L[Fichier de verrouillage]
  G --> X[Index des signatures<br/>pour l'agent]
  F & L & X --> PR[PR dans le dépôt<br/>du consommateur]
  PR --> K[Compilation : la liste<br/>des appels à corriger]
  RT[Bibliothèque d'exécution<br/>auth, reprises, pagination] -.-> F
```

- Une commande écrit dans le dépôt du consommateur le code typé des seules opérations qu'il utilise, un fichier de verrouillage et un index des signatures pour l'agent. Le tout passe par une PR relue.
- Le code généré reste fin. Il s'appuie sur une **petite bibliothèque d'exécution par langage**, écrite à la main et packagée (authentification, reprises, pagination, idempotence). Elle change rarement, se publie sur un flux interne ou privé et s'audite facilement.
- Le générateur porte peu de logique : un générateur maison sur notre modèle intermédiaire devient abordable. Pour .NET, un essai Native AOT tranche entre générateur maison et générateur libre limité aux modèles (beaucoup sérialisent par réflexion, ce qui casse en Native AOT ; les unions et les énumérations tolérantes s'y traduisent mal).
- Le **paquet publié** reste une option, plus tard, pour un partenaire qui l'exige : sur un flux privé par partenaire, jamais sur un registre public (décidé, §12).
- Générateur et bibliothèque sont aussi livrables **hors ligne** (binaire et lot de contrats signé).

Par transition : A — la régénération donne le diff exact, la compilation la liste de travail, le guide de migration (P3.4) et la commande de migration (P5.5) font le reste. B — un agent ou un développeur s'en sert comme d'un client ; les humains qui veulent un paquet l'auront en option. C — l'agent découvre par MCP, génère les seules opérations utiles, code contre le mock, et le compilateur l'empêche d'inventer.

### Points de vigilance

- **Responsabilité** (décidé, §12) : l'équipe API Foundry corrige le générateur ; l'équipe propriétaire répond à ses partenaires.
- **Licences** : en-tête de licence explicite sur le code livré aux partenaires ; licences des modèles de génération tiers vérifiées.
- **Chaîne d'approvisionnement** : signature et provenance du générateur et de la bibliothèque, noms de paquets réservés, jetons de publication protégés.
- **Taille des diffs** : une régénération complète produit des diffs illisibles ; générer seulement les opérations utilisées.

## 9. Hors périmètre

- Servir des mocks ou des réponses simulées : rôle de Microcks.
- Une console d'appel vers la production.
- La facturation et les offres commerciales aux partenaires.
- L'accès des partenaires à la production : le portail s'arrête à la recette.
- La rédaction libre de documentation (guides, tutoriels) au-delà de ce que le contrat et les exemples portent (voir Q5).

## 10. Questions ouvertes

| ID | Question | Pourquoi elle compte |
|---|---|---|
| Q5 | Le portail accueille-t-il des pages libres écrites par les équipes (guides, tutoriels), en Markdown relu en PR ? Piste appréciée, à réfléchir. Pour : contexte métier que le contrat ne dit pas, aussi utile aux agents ; même circuit de revue que le reste. Contre : contenu non vérifié par Microcks ni par le trafic (contraire au principe « rien de non vérifié » sauf marquage explicite), risque de pages périmées, surface de plus à filtrer pour les partenaires | Principe 1, P2, P6.2 |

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
| Le générateur stagne ou produit un code médiocre | Générateur fin sur notre modèle intermédiaire, bibliothèque d'exécution écrite à la main ; le générateur se remplace par langage |
| Un contrat injecte du code ou des instructions dans le code généré | Échappement des textes du contrat, génération vérifiée (P4.8) |
| Génération non reproductible | Fichier de verrouillage (P4.5) |

## 12. Décisions

| Sujet | Décision |
|---|---|
| Partenaires externes (2026-12-07) | Le portail peut être ouvert à des partenaires, avec les bons outils et la sécurité avant tout (P6) |
| Forme du code client (2026-12-07) | Généré à la demande dans le dépôt du consommateur, relu en PR, avec verrou et index pour l'agent ; petite bibliothèque d'exécution packagée ; paquet publié en option plus tard (§8) |
| Ordre des tranches (2026-12-07) | P1 et P2 d'abord, puis P3, puis P4 et P5 ; P6 livré en entier avant d'ouvrir le portail au premier partenaire |
| Langages du code client (2026-12-07) | .NET, Python et Java |
| Partenaires et code client (2026-12-07) | Code généré et bibliothèque d'exécution sur flux privé ; aucun paquet sur registre public |
| Écriture des partenaires (2026-12-07) | Lecture seule : un partenaire ou son agent ne propose pas d'évolution de contrat |
| Bac à sable partenaire (2026-12-07) | Un mock dédié par partenaire, isolé du mock interne et des autres partenaires |
| Native AOT (2026-12-07) | Obligatoire pour le code client .NET et sa bibliothèque d'exécution |
| Responsabilités (2026-12-07) | L'équipe API Foundry possède le générateur ; l'équipe propriétaire d'une API supporte ses partenaires |
| Lieu du portail (2026-12-07) | Dans Foundry autonome, avec son identité, sa langue et son thème clair / sombre |
| CLI (2026-12-07) | Une seule CLI `foundry`, l'API en argument (P5.1) |
| Transition (2026-12-07) | Les trois transitions sont visées : d'une version à la suivante, d'appels à la main à du code typé, vers les agents. Régénérer le code client par une commande dès que l'API change est un objectif (§8) |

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

La commande qui génère le code des opérations utilisées dans le dépôt, l'appel typé, la bibliothèque d'exécution par langage, la provenance et les vérifications. Couvre P4.

<img src="maquettes/portal-sdk.png" alt="Maquette de l'onglet SDK d'une API" width="880">

### Changements et migration

Un changement cassant rejoué sur les exemples et le trafic, les consommateurs touchés, un guide avant / après et la commande de migration. Couvre P3 et P5.5.

<img src="maquettes/portal-changes.png" alt="Maquette de la page Changements d'une API avec guide de migration" width="880">

### CLI d'API

La même opération au terminal avec la CLI unique `foundry` : sur le mock, en erreur déclarée, décrite en JSON pour un agent, puis sur la recette. Couvre P5.

<img src="maquettes/portal-cli.png" alt="Maquette de la CLI générée depuis les contrats" width="880">

### Portail partenaires

Un partenaire ne voit que les API ouvertes à son entreprise. Bac à sable immédiat sur le mock, recette sur accord de l'équipe propriétaire, production hors du portail ; ses outils et la sécurité du portail. Couvre P6.

<img src="maquettes/portal-partners.png" alt="Maquette du portail partenaires : applications, clés par environnement, outils et sécurité" width="880">
