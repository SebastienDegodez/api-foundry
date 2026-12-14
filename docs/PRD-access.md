# API Foundry : identité, espaces et accès : exigences produit

| | |
|---|---|
| Statut | **Brouillon** : à relire avant le découpage en épics et stories |
| Date | 2026-12-14 |
| Rapport aux PRD existants | Complète [PRD.md](PRD.md) (phase 1) et [PRD-portal.md](PRD-portal.md) (phase 2). Là où il les précise, les changements sont listés au §4 |
| Suite prévue | Plusieurs Microcks par espace : un PRD à part (§9) |

## 1. Résumé

Aujourd'hui, Foundry tire tout de la revendication OIDC `groups` : un nom de groupe est un espace d'équipe, le groupe `foundry-admins` administre l'instance. Une personne sans espace, comme un administrateur, se heurte à « choisissez votre espace d'équipe avec l'en-tête Foundry-Team-Space ». Une entreprise ne peut pas toujours nommer ses groupes comme Foundry l'attend.

Ce PRD donne à Foundry son propre modèle d'accès, à trois niveaux : l'instance, qui sert une entreprise et a ses administrateurs plateforme ; les espaces, un par équipe, créés dans l'instance ; et dans chaque espace, des rôles. Un rôle a pour membres des personnes ou des groupes du fournisseur d'identité, quel que soit leur nom. Le fournisseur d'identité, OIDC ou OAuth2, ne sert qu'à se connecter.

Il ajoute :

- un menu profil en haut à droite : qui je suis, mes espaces, la déconnexion ;
- la gestion des espaces et de leurs membres, par l'administrateur plateforme et par les administrateurs de chaque espace ;
- la propriété explicite de chaque API, avec revendication et validation ;
- la visibilité d'une API : interne ou privée ;
- des jetons d'accès personnels pour la CLI et la connexion des agents par MCP, sûres par construction.

## 2. Problème et valeur

| Problème | Valeur attendue |
|---|---|
| Les groupes de l'entreprise ont des noms imposés (`GRP-SEC-PAY-0042`) | Foundry associe n'importe quel groupe à un rôle |
| Une personne de plusieurs équipes ne sait pas dans quel espace elle travaille | Elle choisit son espace dans le menu profil |
| Un administrateur sans espace voit une erreur | Il arrive sur l'Administration |
| Une API sans dépôt rattaché est modifiable par toutes les équipes | Toute API a un propriétaire désigné ; sans propriétaire, personne ne la modifie |
| Une API sensible est visible de toutes les équipes | Son équipe peut la rendre privée |
| La CLI et les agents n'ont pas d'accès propre, et le fournisseur OAuth2 ne donne pas de jeton utilisable | Foundry émet ses propres jetons, limités, expirants et révocables |

**Indicateurs :** part des API du catalogue avec propriétaire ; délai entre une revendication et sa validation ; nombre de jetons actifs sans usage depuis 30 jours.

## 3. Utilisateurs

| Rôle Foundry | Ce qu'il fait | Persona |
|---|---|---|
| Opérateur de la plateforme | Installe Foundry, déclare le fournisseur d'identité et les premiers administrateurs dans la configuration | Malik |
| Administrateur plateforme | Crée les espaces, affecte les rôles, rattache les dépôts, affecte et valide la propriété des API, règle les options | Nadia, ingénieure plateforme |
| Administrateur d'espace | Gère les membres de son espace, choisit la visibilité de ses API | Inès, propriétaire de l'API paiements |
| Contributeur | Travaille dans l'espace : génère, relit, décide, ouvre des PR, revendique une API | Claire (paiements), Karim (checkout et paiements) |
| Agent IA | Agit au nom d'une personne, dans un espace, avec moins de droits qu'elle | L'agent de Karim |

Une personne peut avoir un rôle dans plusieurs espaces. Il n'y a pas de rôle « Lecteur » : les autres équipes lisent les API internes par le catalogue (A5).

## 4. Principes

Les principes de la phase 1 et de la phase 2 restent vrais. Celui-ci en ajoute :

1. **OIDC ou OAuth2 connecte, Foundry autorise.** Le fournisseur dit qui est la personne et à quels groupes elle appartient ; Foundry décide de ce qu'elle peut faire. Foundry n'impose aucun nom de groupe.
2. **Une entreprise par instance, un fournisseur à la fois.** Le fournisseur est déclaré dans la configuration, jamais dans l'interface.
3. **Fermé par défaut.** Une personne sans rôle ne voit aucun espace. Une API sans propriétaire ne se modifie pas et ne montre pas son détail.
4. **Personne ne s'accorde un droit à soi-même.** Une revendication est validée par l'administrateur plateforme, ou par quelqu'un qui n'est pas membre de l'espace qui revendique.
5. **Un jeton a moins de droits que la personne.** Un jeton d'accès personnel ou un jeton d'agent porte un espace et des permissions explicites ; ses droits effectifs sont, à chaque appel, ceux du jeton limités par les droits actuels de la personne.
6. **Un agent n'écrit qu'une proposition.** Elle est relue par un humain dans Foundry avant toute PR ; rien ne demande jamais un secret à l'agent.
7. **Tout est tracé.** Chaque affectation, revendication, validation, changement de visibilité et émission ou révocation de jeton est journalisé avec son auteur (phase 1, §11 Audit).

**Ce qui change par rapport aux PRD existants.** Ces évolutions sont voulues :

- Phase 1, §11 Isolation, et `docs/architecture/context-map.md` § Team spaces and identity : les espaces ne sont plus déduits des groupes OIDC ; ils sont créés dans Foundry, et les groupes y sont associés à des rôles.
- Phase 1, H12 : l'authentification autonome peut aussi passer par un fournisseur OAuth2 (GitHub par exemple). Intégré à Microcks, la session de l'hôte reste reprise.
- Règle de propriété des API (`docs/domain/event-model/api-ownership/`) : une API sans dépôt rattaché n'est plus « commune, modifiable par toutes les équipes ». Elle est sans propriétaire jusqu'à son affectation.
- Phase 2, P1.1 : le filtre « Communes » devient « Sans propriétaire ».
- Phase 2, principe 5 et P1.2 : une API privée n'est vue que de son espace.
- Phase 2, P2.5 : les droits d'un agent sont ceux de son jeton (un espace et des permissions consentis), limités par ceux de la personne (A6) ; il lit le contexte de cet espace seul.
- Phase 2, P2.6 : la page « Pour les agents » explique la connexion par flux d'autorisation, sans jeton à copier, et renvoie vers « Agents connectés ».

## 5. Glossaire

| Terme | Définition |
|---|---|
| Fournisseur d'identité | Le service OIDC ou OAuth2 de l'entreprise : Keycloak, PingID, Entra ID, GitHub… Un seul par instance |
| Identité | Ce que Foundry retient du fournisseur : identifiant stable, nom, e-mail, groupes externes |
| Groupe externe | Un groupe tel que le fournisseur l'envoie (`GRP-SEC-PAY-0042`, `acme/payments`), avec un libellé choisi dans Foundry |
| Espace | Partition isolée d'une équipe (phase 1, §5), créée dans Foundry |
| Rôle | Administrateur plateforme pour l'instance ; Administrateur ou Contributeur pour un espace |
| Membre d'un rôle | Une personne ou un groupe externe |
| Propriétaire d'une API | L'espace qui la possède : par rattachement de son dépôt, par affectation ou par revendication validée |
| Revendication | Demande d'un espace à devenir propriétaire d'une API sans propriétaire |
| Visibilité | Interne (toutes les équipes de l'instance lisent l'API) ou privée (son espace seul) |
| Jeton d'accès personnel | Jeton émis par Foundry à une personne, pour un espace et des permissions, utilisé par la CLI et les pipelines |
| Jeton d'agent | Jeton émis par Foundry à un agent, au nom d'une personne, après son consentement |
| Élicitation | Demande que le serveur MCP adresse à la personne, par son client MCP, pendant une action d'agent ; ici, seulement pour la connecter à l'API Foundry |
| API Foundry MCP | Le serveur MCP de l'instance, porte d'entrée des agents |

## 6. Exigences par tranche

Ordre proposé : A1 et A2, puis A3, puis A4 et A5, puis A6.

### A1 : Fournisseur d'identité

| ID | Exigence |
|---|---|
| A1.1 | L'opérateur déclare un seul fournisseur dans la configuration : type `oidc` (découverte `/.well-known/openid-configuration`) ou `oauth2` (adresses d'autorisation, de jeton et d'informations utilisateur ; préréglage GitHub, github.com ou GitHub Enterprise Server) |
| A1.2 | La configuration dit quelle revendication ou quel champ donne l'identifiant stable, le nom, l'e-mail et les groupes. Pour GitHub, les groupes sont les équipes `organisation/équipe` des organisations admises |
| A1.3 | Le secret du client vient d'un Secret existant, jamais de l'interface ni d'une valeur en clair dans la configuration |
| A1.4 | Un réglage manquant ou invalide arrête le démarrage avec un message qui le nomme |
| A1.5 | La connexion se fait côté serveur ; le navigateur ne garde qu'un cookie de session (story #464). La déconnexion supprime la session, et en OIDC termine aussi celle du fournisseur |
| A1.6 | Les groupes sont relus à chaque renouvellement de session : un retrait de groupe s'applique au plus tard au renouvellement suivant |
| A1.7 | L'Administration montre le fournisseur en lecture seule et, pour la personne connectée, ce que le fournisseur envoie : identifiant, nom, e-mail, groupes. Aucun jeton n'est affiché |

### A2 : Espaces et rôles

| ID | Exigence |
|---|---|
| A2.1 | Les premiers administrateurs plateforme viennent de la configuration (groupes externes ou personnes). Ceux-là ne se retirent pas depuis l'interface |
| A2.2 | L'administrateur plateforme crée un espace (identifiant immuable, nom affiché modifiable), l'archive (A2.9), et affecte des membres à ses rôles Administrateur et Contributeur |
| A2.3 | Un membre est une personne (par son identifiant, avant même sa première connexion si l'identifiant est son e-mail) ou un groupe externe, avec un libellé |
| A2.4 | L'administrateur d'un espace ajoute et retire les membres de son espace et nomme d'autres administrateurs de cet espace ; il ne voit aucun autre espace |
| A2.5 | Le rôle effectif d'une personne dans un espace est le plus fort de ceux qu'elle reçoit, directement ou par un groupe |
| A2.6 | Un retrait de rôle dans Foundry s'applique à la requête suivante, jetons compris |
| A2.7 | L'administrateur plateforme gère les espaces sans en lire le contenu (trafic, mémoire, dictionnaires, propositions). Pour y travailler, il s'y affecte un rôle, ce qui est tracé |
| A2.8 | L'administrateur plateforme rattache des dépôts à un espace dans l'Administration ; les rattachements de la configuration actuelle servent de valeurs de départ |
| A2.9 | Un espace qui possède des API ne s'archive qu'une fois chacune d'elles transférée à un autre espace ou supprimée. Supprimer une API la retire du catalogue de Foundry : Microcks la garde, et Foundry l'ignore aux passes suivantes jusqu'à ce que l'administrateur plateforme la rétablisse |
| A2.10 | Toute personne connectée voit la liste des espaces (nom seulement) et demande à en rejoindre un ; elle n'a qu'une demande en cours par espace, et peut la retirer |
| A2.11 | Un administrateur de l'espace, ou l'administrateur plateforme, accepte la demande, en choisissant le rôle (Contributeur par défaut), ou la refuse ; la personne voit la réponse. Il peut aussi ajouter la personne lui-même, sans demande |

### A3 : Profil et choix de l'espace

| ID | Exigence |
|---|---|
| A3.1 | Un menu en haut à droite montre le nom, l'e-mail et l'espace courant de la personne ; il donne le choix parmi ses espaces, avec son rôle dans chacun, et la déconnexion |
| A3.2 | L'espace choisi est retenu d'une visite à l'autre ; chaque appel de la page le transmet, la personne n'a jamais à le saisir |
| A3.3 | Le menu donne accès à l'Administration à un administrateur plateforme, et à « Mes jetons » et « Agents connectés » (A6) à tous |
| A3.4 | Une personne sans espace voit « Vous n'appartenez à aucun espace » et peut demander à en rejoindre un (A2.10) ; un administrateur plateforme sans espace arrive sur l'Administration. Aucun refus technique n'est montré |
| A3.5 | Intégré à Microcks, le menu reste mais la déconnexion appartient à l'hôte |

### A4 : Propriété des API

| ID | Exigence |
|---|---|
| A4.1 | Une API importée depuis un dépôt rattaché à un espace appartient à cet espace ; une affectation explicite l'emporte sur ce rattachement |
| A4.2 | Une API sans propriétaire est listée au catalogue pour toutes les équipes : nom, version, protocole, date d'import, état « Sans propriétaire ». Ni contrat, ni opérations, ni exemples, ni audit, ni écarts, ni adresse de mock. Aucune équipe ne la modifie |
| A4.3 | L'administrateur plateforme affecte une API à un espace, la transfère à un autre ou lui retire son propriétaire, à tout moment |
| A4.4 | Tout membre d'un espace revendique pour cet espace une API sans propriétaire ; un espace n'a qu'une revendication en cours par API, et peut la retirer |
| A4.5 | L'administrateur plateforme valide ou refuse une revendication |
| A4.6 | Si l'option est active, une personne valide une revendication si elle est membre d'un autre espace et n'est pas membre de l'espace qui revendique, ni directement ni par un groupe. Exemple : Karim, membre de checkout et de paiements, revendique api-paiement pour paiements ; il ne peut pas la valider au titre de checkout. Léa, membre de checkout seulement, le peut |
| A4.7 | L'option de validation par un autre espace est active par défaut ; l'administrateur plateforme la désactive dans l'Administration, et seul lui valide alors |
| A4.8 | Si plusieurs espaces revendiquent la même API, seul l'administrateur plateforme tranche ; une validation clôt les autres revendications |
| A4.9 | L'Administration montre les revendications en attente ; un espace voit les siennes et leur état |

### A5 : Visibilité des API

| ID | Exigence |
|---|---|
| A5.1 | Une API est interne par défaut : toutes les équipes de l'instance la lisent au catalogue, comme le prévoit la phase 2 |
| A5.2 | Un administrateur de l'espace propriétaire la rend privée, ou interne à nouveau ; le changement est tracé |
| A5.3 | Une API privée n'existe pas pour les autres espaces : ni au catalogue, ni à la recherche, ni par son adresse, qui répond comme une API inexistante (même règle que NFR-P07 de la phase 2) |
| A5.4 | Une API privée ne peut pas être ouverte à un partenaire (P6 de la phase 2) |
| A5.5 | Foundry ne cache rien dans Microcks lui-même ; la page de l'API le dit à l'administrateur qui la rend privée |

### A6 : Jetons et agents

| ID | Exigence |
|---|---|
| A6.1 | Une personne crée un jeton d'accès personnel pour un espace où elle a un rôle, avec des permissions explicites (lecture, génération, proposition) et une expiration obligatoire |
| A6.2 | L'administrateur plateforme fixe la durée maximale (90 jours par défaut), les permissions permises et peut désactiver les jetons personnels |
| A6.3 | Le jeton est montré une seule fois, puis conservé seulement sous forme d'empreinte ; il porte un préfixe reconnaissable par les outils de détection de secrets |
| A6.4 | La personne voit ses jetons (nom, espace, permissions, expiration, dernier usage) et les révoque ; un administrateur d'espace révoque ceux de son espace ; l'administrateur plateforme révoque tous les jetons |
| A6.5 | Un agent se connecte par un flux d'autorisation OAuth 2.1 (code et PKCE) : la personne se connecte au fournisseur, choisit l'espace, les permissions et la durée, et consent. L'agent ne reçoit jamais un jeton personnel, ni un jeton du fournisseur, ni le cookie de session |
| A6.6 | Le jeton d'agent est de courte durée, lié à l'adresse du serveur MCP auquel il est destiné, et renouvelé avec rotation. Un jeton présenté à un autre service est refusé |
| A6.7 | Le serveur MCP ne relaie jamais le jeton qu'il reçoit vers l'API Foundry ; il obtient pour cet appel un jeton qui ne donne pas plus de droits |
| A6.8 | La seule écriture d'un agent est une proposition (P2.4 de la phase 2) : elle attend la relecture d'un humain dans Foundry, comme toute autre, et rien ne part en PR sans cette relecture. La proposition nomme la personne et l'agent |
| A6.9 | La connexion de l'agent à l'API Foundry passe par une élicitation qui ouvre une page dans le navigateur ; le consentement s'y donne, hors du client MCP et du modèle. Aucune élicitation ne demande un secret ni un identifiant, et le jeton obtenu n'est jamais montré au client ni au modèle |
| A6.10 | « Agents connectés » montre chaque agent autorisé (client, espace, permissions, dernière activité) ; la personne le déconnecte, ce qui révoque ses jetons |
| A6.11 | Le journal d'audit nomme, pour chaque action d'un agent ou d'un jeton, la personne et le jeton ou l'agent |
| A6.12 | Le serveur MCP est livré sous le nom API Foundry MCP : aucun composant tiers n'est nommé dans ce que voient l'agent ou la personne (nom annoncé par le serveur, adresses, pages) |
| A6.13 | API Foundry MCP est un composant facultatif de l'instance : sans lui, Foundry fonctionne entièrement, et aucune de ses dépendances n'est installée |

## 7. Exigences transverses

| ID | Exigence |
|---|---|
| NFR-A01 | Aucun jeton, code d'autorisation ni identifiant de session n'est écrit dans les journaux |
| NFR-A02 | Hors de son espace, une API privée, une revendication ou un membre ne se devine ni ne s'énumère : même réponse que pour une ressource inexistante |
| NFR-A03 | Les droits sont vérifiés par l'API à chaque appel ; la page ne fait que masquer ce que l'API refuserait |
| NFR-A04 | Les jetons personnels et d'agent ont un débit limité, par jeton |
| NFR-A05 | Revue de sécurité de l'authentification, des jetons et du flux d'agent (catégories de l'OWASP API Top 10) avant la première mise en service |
| NFR-A06 | Les rôles, les propriétés, les revendications et les jetons sont gardés dans le stockage de l'état (fichiers, SQLite, puis PostgreSQL : décision « Stockage de l'état » de la phase 2), jamais dans git |

## 8. Droits

| Action | Admin plateforme | Admin d'espace | Contributeur | Autre espace |
|---|---|---|---|---|
| Créer, archiver un espace ; rattacher des dépôts | ✔ | | | |
| Gérer les membres et les rôles de l'espace, accepter une demande d'adhésion | ✔ | ✔ | | |
| Demander à rejoindre un espace | | | | ✔ |
| Affecter, transférer, retirer le propriétaire d'une API | ✔ | | | |
| Revendiquer une API sans propriétaire | | ✔ | ✔ | |
| Valider une revendication | ✔ | ✔ si non membre de l'espace qui revendique (option) | ✔ idem | |
| Rendre une API privée ou interne | | ✔ | | |
| Générer, relire, décider, ouvrir une PR | | ✔ | ✔ | |
| Lire le contenu de l'espace (trafic, mémoire, propositions) | | ✔ | ✔ | |
| Lire une API interne au catalogue | ✔ | ✔ | ✔ | ✔ |
| Lire une API privée | | ✔ | ✔ | |

## 9. Hors périmètre

- Plusieurs Microcks par espace : un PRD à part.
- Plusieurs fournisseurs d'identité en même temps, plusieurs entreprises sur une instance.
- La liaison d'une même personne connue par deux fournisseurs.
- Le provisionnement des comptes et des groupes par SCIM.
- La connexion interactive de la CLI (flux par appareil) : la CLI utilise les jetons personnels.
- La lecture des groupes par une API du fournisseur quand le jeton ne les porte pas (par exemple au-delà de la limite de groupes d'Entra ID).
- Un rôle Lecteur.
- Les comptes et droits des partenaires externes : P6 de la phase 2.
- Le serveur MCP lui-même et ses outils : P2 de la phase 2. Ce PRD n'en fixe que l'accès.

## 10. Questions ouvertes

| ID | Question | Pourquoi elle compte |
|---|---|---|
| QA1 | Le serveur MCP bâti sur reShapr tient-il A6.5 à A6.13 : jetons émis par Foundry, connexion des clients MCP, élicitation vers l'API Foundry sans relais de jeton, nom API Foundry MCP partout ? À tester par un essai, mené en même temps que celui du serveur d'autorisation, avant de découper A6 | Évite d'écrire le serveur MCP |

## 11. Risques

| Risque | Parade |
|---|---|
| Un administrateur perd l'accès à l'instance | Premiers administrateurs dans la configuration, non retirables depuis l'interface (A2.1) |
| Une personne s'auto-affecte une API par un double rôle | Exclusion de toute personne membre de l'espace qui revendique, groupes compris (A4.6) |
| Un jeton fuit | Préfixe détectable, empreinte seule, expiration obligatoire, révocation, droits limités à ceux de la personne (A6.1 à A6.4) |
| Un agent agit au-delà de ce que la personne veut | Consentement explicite, jeton lié au serveur MCP, seule écriture une proposition relue dans Foundry (A6.5 à A6.8) |
| Un agent obtient un secret par une élicitation | Aucune élicitation ne demande de secret ; connexion hors du client MCP (A6.9) |
| Une API privée fuit par Microcks | Limite dite à l'administrateur (A5.5) ; le multi-Microcks du PRD suivant la traitera |
| Les groupes du fournisseur changent sans que Foundry le sache | Relecture au renouvellement de session (A1.6), page « ce que le fournisseur envoie » (A1.7) |

## 12. Décisions

| Sujet | Décision |
|---|---|
| Modèle d'accès (2026-12-14) | Trois niveaux : l'instance et ses administrateurs plateforme, les espaces créés dans l'instance, des rôles par espace dont les membres sont des personnes ou des groupes externes |
| Fournisseur d'identité (2026-12-14) | Un seul à la fois, OIDC ou OAuth2, déclaré dans la configuration |
| Entreprises (2026-12-14) | Une entreprise par instance |
| Rôles (2026-12-14) | Administrateur plateforme ; par espace, Administrateur et Contributeur. Pas de rôle Lecteur |
| API sans propriétaire (2026-12-14) | Connue de tous, sans son détail ; l'administrateur plateforme l'affecte, ou valide une revendication |
| Validation par un autre espace (2026-12-14) | Permise à tout membre d'un autre espace qui n'est pas membre de l'espace qui revendique ; option désactivable par l'administrateur plateforme |
| Jetons (2026-12-14) | Jetons personnels inclus, avec la connexion des agents par MCP la plus sûre possible, élicitation comprise |
| Multi-Microcks (2026-12-14) | Hors de ce PRD : un PRD à part |
| Serveur MCP (2026-12-14) | API Foundry MCP : une image propre à Foundry, bâtie sur un serveur MCP libre (reShapr), sans son interface ; composant facultatif avec sa propre base de données (A6.12, A6.13) |
| Écriture d'un agent (2026-12-14) | Une proposition relue dans Foundry, sans confirmation dans le client MCP (A6.8) |
| Archivage d'un espace (2026-12-14) | Ses API sont d'abord transférées à un autre espace ou supprimées (A2.9, ancienne QA3) |
| Personne sans espace (2026-12-14) | Elle demande à rejoindre un espace ; un administrateur de l'espace accepte, ou l'ajoute lui-même (A2.10, A2.11, ancienne QA4) |
| Jetons d'agent (2026-12-14) | Foundry les émet, avec un serveur d'autorisation éprouvé intégré à son processus, sans service de plus et jamais écrit à la main ; le fournisseur d'identité sert toujours à la connexion de la personne. Le choix est confirmé par un essai Native AOT avant de découper A6 (ancienne QA2) |
| CLI (2026-12-14) | Pas de connexion interactive pour l'instant : jetons personnels seulement (ancienne QA5) |
