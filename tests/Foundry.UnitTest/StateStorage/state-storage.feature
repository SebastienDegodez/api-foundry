@state-storage
Feature: Choisir le stockage de l'état : fichiers ou SQLite

  Malik, opérateur de la plateforme qui installe Foundry avec le chart Helm, choisit où Foundry range l'état qu'il
  produit : en fichiers dans le répertoire des décisions (`file`, le défaut) ou dans une base SQLite (`sqlite`), afin
  de profiter d'une base embarquée sans exploiter de serveur de base, tout en gardant le mode fichiers pour les
  instances déjà installées (PRD du portail §12). Ce qu'un humain rédige et que Microcks consomme reste dans git.

  Le mode se lit au démarrage dans le réglage foundry.storage.mode ; la base SQLite est un fichier dont le schéma
  déclaratif du chart a été appliqué avant le démarrage, Foundry ne l'applique jamais (Q3). Un démarrage de Foundry
  construit ses repositories et gateways d'état selon ses réglages ; un redémarrage les construit à nouveau sur le même
  répertoire et la même base. Une étiquette de l'espace d'équipe se lit avec les libellés français du produit ; une
  date et une heure s'y lisent en UTC. Le contrat proposé de payment-webhooks a une opération « POST
  /webhooks/settlements » et a été proposé le 2027-01-05 à 16:00, ce qu'aucun résultat ne lit. Les scénarios entrent
  par l'acceptation, la liste des contrats proposés, la liste des décisions et l'oubli des propositions expirées, avec
  une horloge en mémoire ; l'application du schéma par Atlas et le redémarrage de l'hôte sont prouvés par le test
  d'intégration de Foundry, le chart par son test de rendu.

  Les autres états se lisent par leurs listes : changements de contrat, exemples livrés avec la lecture de Microcks,
  chemins et audits. Leurs PR vivent dans le dépôt GitHub paiements/acme-payments (branche main) ; l'exemple livré a été
  produit depuis le trafic, sa PR part de la branche foundry/examples et épingle le commit 4f2a9c1, et la lecture de
  Microcks le dit importé, son dernier test réussi à la même heure, et n'est périmée qu'après une heure ; le fichier
  acme-payments.yaml décrit « POST /payments » sans réponse d'erreur. Aucun résultat ne lit ces valeurs autrement que
  pour comparer les deux modes.

  Le contexte d'équipe et l'IA se lisent par leurs cas d'usage de lecture : la mémoire de l'équipe, l'usage de l'IA de
  l'administrateur et les sorties de l'IA que la génération reprend. Une valeur de la mémoire s'écrit « champ = valeur » ;
  elle est proposée à la promotion une fois confirmée dans 3 propositions, et le dossier .foundry de payments-team n'en
  promeut aucune. Les appels à l'IA sont faits par openai, modèle gpt-4o-mini, compétence gap-filling, 1 réponse acceptée
  sur 1 demandée ; l'usage se lit depuis le 2026-01-01. La sortie de l'IA répond au trou request.body.amount de
  l'opération « POST /refunds », dont l'empreinte est faite de 64 « a », avec l'origine « ai openai gpt-4o-mini ».

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Inès retrouve après un redémarrage en mode sqlite le contrat proposé qu'elle a accepté
    Given une instance de Foundry dont le mode de stockage est « sqlite »
    And un contrat proposé depuis le trafic de payment-webhooks dans l'espace payments-team, accepté par Inès le 2027-01-06 à 10:00
    When Foundry redémarre sur la même base
    Then l'espace d'équipe de payments-team montre ce contrat « acceptée par Inès le 2027-01-06 à 10:00 »

  @AC-02 @happy-path
  Scenario: S2_Malik met à jour une instance en fichiers sans régler le stockage et Foundry relit l'état existant
    Given un répertoire des décisions écrit en mode fichiers, avec un contrat proposé de payment-webhooks dans l'espace payments-team accepté par Inès le 2027-01-06 à 10:00 et sa décision au journal
    When Foundry démarre sans réglage de mode de stockage
    Then Foundry tourne en mode « file »
    And l'espace d'équipe de payments-team montre ce contrat « acceptée par Inès le 2027-01-06 à 10:00 »
    And le journal des décisions de payments-team garde l'acceptation d'Inès du 2027-01-06 à 10:00 sur ce contrat

  @AC-04 @happy-path
  Scenario Outline: S3_Le même jeu de données de payments-team se lit à l'identique en mode file et en mode sqlite
    Given le même jeu de données de payments-team écrit en mode « file » puis en mode « sqlite » : <jeu de données>
    When on lit <lectures> de payments-team en mode « file » puis en mode « sqlite »
    Then les deux lectures sont identiques

    Examples:
      | lectures                                                 | jeu de données                                                                                                                                                                                                                                           |
      | les propositions, les contrats proposés et les décisions | une proposition soumise le 2027-01-05 à 09:00, une autre le 2027-01-05 à 09:30, le contrat proposé de payment-webhooks accepté par Inès le 2027-01-06 à 10:00 et le rejet par Inès le 2027-01-06 à 10:05 d'un contrat proposé de legacy-batch            |
      | les changements de contrat                               | la correction du contrat apis/acme-payments.yaml livrée par Inès dans la PR 482 le 2027-01-06 à 10:00 et sa mise à jour livrée par Malik dans la PR 497 le 2027-01-07 à 09:00                                                                            |
      | les exemples livrés                                      | l'exemple remboursement-partiel-25-eur de l'opération refunds.create d'acme-payments 2.3.0 relu par Inès, livré par la PR 482 ouverte le 2027-01-06 à 10:00 et fusionnée le 2027-01-07 à 09:00, importé dans Microcks à la lecture du 2027-01-07 à 09:30 |
      | les décisions de chemins                                 | le chemin /payments/{paymentId} confirmé par Inès le 2027-01-06 à 10:00 et /refunds/{id} corrigé en /refunds/{refundId} par Malik le 2027-01-06 à 10:05                                                                                                  |
      | les audits                                               | l'audit du 2027-01-06 à 10:00 du fichier acme-payments.yaml d'acme-payments 2.3.0, avec les constats des règles de Foundry                                                                                                                               |
      | la mémoire                                               | « currency = EUR » confirmée par Inès dans 3 propositions le 2027-01-06 à 10:00, « currency = GBP » confirmée dans 3 propositions puis écartée pour de bon par Inès le 2027-01-06 à 10:05                                                              |
      | l'usage de l'IA                                          | un appel à l'IA le 2027-01-06 à 10:00 pour combler les trous de « POST /refunds » d'acme-payments 2.3.0 et un autre le 2027-01-06 à 10:05 demandé à nouveau                                                                                            |
      | les sorties de l'IA                                      | la réponse 25.00 de l'IA au trou request.body.amount de « POST /refunds » d'acme-payments 2.3.0                                                                                                                                                          |

  @AC-05 @happy-path
  Scenario: S4_La base d'une instance en mode sqlite ne range que l'état que Foundry produit
    Given une instance de Foundry dont le mode de stockage est « sqlite »
    When on liste les tables de sa base
    Then chacune range un état que Foundry produit ou la version du schéma : « la version du schéma », « les propositions », « les fusions automatiques », « les pull requests ouvertes », « les contrats proposés », « les décisions », « le catalogue », « les opérations des API », « les comptes de trafic des répliques », « les comptes de trafic additionnés », « les décisions d'écarts », « les changements de contrat », « les exemples livrés », « les lectures de Microcks », « la dernière lecture des API de Microcks », « les décisions de chemins », « les audits », « la mémoire des équipes », « les mises en place des équipes », « les appels à l'IA », « les sorties de l'IA », « les relectures des guides de migration », « les avis aux consommateurs », « les évolutions de contrat proposées », « les dates de fin de service des versions », « les décisions de visibilité des API », « les adresses de recette des API », « la vue publique du catalogue », « les décisions d'ouverture aux partenaires », « les vues des partenaires », « les mocks des partenaires », « les dépôts bac à sable », « les entreprises partenaires », « les décisions de rôles des espaces », « les décisions de droits sur une API », « les dépôts des espaces », « les affectations des API », « les revendications des API », « la validation par une autre équipe », « les suppressions des API », « les notes des contrats », « les notes à calculer », « les contrats illisibles à noter », « les apports de Foundry et Microcks », « les guides des API », « les cartes des agents », « les agents des personnes », « les dernières activités des agents », « les appels des agents », « les archivages des espaces », « les décisions sur les espaces », « les clés de la session du navigateur », « les sessions du navigateur », « les dépôts SDK », « les contrats suivis par les dépôts SDK », « les jetons personnels », « les dernières lectures des porteurs de jetons », « les demandes pour rejoindre un espace », « les forges de confiance », « les limites des jetons personnels », « les pipelines de confiance », « les créations demandées avec une clé »
    And aucune ne range de contrat d'un dépôt, d'exemple d'un dépôt, de règle de génération ni de page Markdown

  @AC-06 @edge-case
  Scenario: S5_Passer une instance de file à sqlite n'importe pas le contrat proposé gardé en fichier
    Given une instance en mode « file » dont le répertoire des décisions garde un contrat proposé de payment-webhooks de payments-team
    When Malik passe l'instance en mode « sqlite » sur une base neuve
    Then l'espace d'équipe de payments-team ne montre aucun contrat proposé
    And le fichier du contrat proposé reste sur le volume, inchangé

  @AC-07 @happy-path
  Scenario: S6_En mode sqlite la purge oublie la proposition soumise avant la rétention de 7 jours
    Given une instance de Foundry dont le mode de stockage est « sqlite »
    And la rétention de payments-team à 7 jours, le défaut
    And une proposition de payments-team soumise le 2027-01-01 à 09:00 et une autre le 2027-01-02 à 11:00
    When la purge passe le 2027-01-09 à 10:00
    Then la proposition du 2027-01-01 à 09:00 est oubliée, sa ligne supprimée de la base
    And la proposition du 2027-01-02 à 11:00 reste

  @AC-09 @error-case
  Scenario Outline: S7_Foundry refuse de démarrer en mode sqlite sur une base d'une autre version de schéma
    Given une instance de Foundry en mode « sqlite » dont la base est <base>
    When Foundry démarre sur cette base
    Then il refuse de démarrer en nommant la version trouvée « <trouvée> » et la version attendue « 48 »
    And il ne crée ni ne modifie aucune table de la base

    Examples:
      | base                      | trouvée |
      | au schéma de version 0    | 0       |
      | sans schéma               | none    |

  @AC-01 @walking-skeleton @happy-path
  Scenario: S10_Inès retrouve après un redémarrage en mode sqlite la valeur qu'elle a écartée pour de bon de la mémoire de son équipe
    Given une instance de Foundry dont le mode de stockage est « sqlite »
    And la mémoire de payments-team qui propose « currency = EUR » et « currency = GBP », chacune confirmée dans 3 propositions
    And Inès qui écarte pour de bon « currency = EUR » le 2027-01-06 à 10:00
    When Foundry redémarre sur la même base
    Then la mémoire de payments-team propose « currency = GBP » et plus « currency = EUR »
    And le répertoire des décisions ne garde aucun fichier
