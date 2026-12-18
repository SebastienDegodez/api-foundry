@api-context
Feature: L'agent de Karim trouve chaque API depuis l'index du catalogue et lit sa fiche en Markdown

  L'agent IA de code qui travaille pour Karim, développeur du service checkout, part d'un seul fichier texte à la racine
  du portail, lié depuis la page catalogue, pour trouver chaque API de la vue interne du catalogue, puis lit sa fiche en
  Markdown avec les liens vers le Markdown de ses opérations (FR-201, FR-202). Le Markdown d'une API est sa fiche écrite
  autrement : le même document, que la dernière passe du catalogue a gardé, avec les mêmes mots, dans la langue demandée ;
  chaque fait y est daté, les heures en UTC, et la mention « ancienne » y figure au-delà du seuil de l'instance, comme sur
  la fiche (NFR-03, NFR-05). Ni l'index ni le Markdown ne citent une donnée privée d'équipe ni une valeur brute de trafic :
  la vue interne n'en contient pas (NFR-02). L'index est le même pour toutes les équipes internes.

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_L'agent de Karim trouve dans l'index du catalogue une entrée par API de la vue interne, dont celle d'acme-payments qui mène à son Markdown
    Given une vue interne du catalogue de 42 API, dont acme-payments
    When l'agent de Karim lit l'index texte à la racine du portail, en suivant le lien de la page catalogue
    Then l'index porte 42 entrées, une par API
    And l'entrée d'acme-payments mène à son Markdown

  @AC-02 @happy-path
  Scenario: S2_L'agent de Karim lit dans le Markdown d'acme-payments les faits datés de sa fiche et un lien vers chacune de ses opérations
    Given acme-payments de payments-team, version 2.3.0, 0 écart contrat / trafic, 61 exemples, audit à 0 erreur et 2 avertissements, 14 opérations
    And la passe du catalogue du 2026-12-09 à 10:20 a vérifié ses écarts et audité son contrat, et le dernier de ses exemples a été livré le 2026-12-08
    When l'agent de Karim lit le Markdown d'acme-payments le 2026-12-09 à 11:00
    Then il y lit l'équipe, la version, les écarts, les exemples et le résumé d'audit, chacun avec sa date :
      | fait              | ligne du Markdown                                                           |
      | équipe et version | payments-team · version 2.3.0                                               |
      | écarts            | 0 écart contrat / trafic · vérifié il y a 40 min · le 2026-12-09 10:20 UTC |
      | exemples          | 61 exemples relus et livrés au 2026-12-08                                   |
      | audit             | audit : 0 erreur, 2 avertissements · audité le 2026-12-09 à 10:20 UTC       |
    And il y trouve un lien vers le Markdown de chacune des 14 opérations
    And le Markdown porte les mêmes équipe, version, écarts, exemples et résumé d'audit que la fiche HTML d'acme-payments, chacun avec la même valeur et la même date

  @AC-03 @edge-case
  Scenario: S3_L'agent de Karim lit dans le Markdown d'acme-loyalty, non vérifiée depuis 9 jours, son équipe, la date de sa dernière vérification et la mention « ancienne », comme sa fiche
    Given le seuil d'ancienneté est de 7 jours
    And acme-loyalty de loyalty-team, version 1.0.0, vérifiée pour la dernière fois le 2026-11-30 à 10:20
    When l'agent de Karim lit son Markdown le 2026-12-09 à 10:20, 9 jours plus tard
    Then il porte l'équipe loyalty-team
    And il porte la date de la dernière vérification et la mention « ancienne », comme la fiche

  @AC-04 @edge-case
  Scenario: S4_L'agent de Karim, connecté pour checkout-team, ne trouve ni dans l'index ni dans le Markdown d'acme-payments les données privées de payments-team
    Given payments-team a le dictionnaire « refundReason : motif métier interne », la note de mémoire « ne jamais exposer l'IBAN », la règle d'équipe « operation-must-have-description », le skill « refund-wording » et le détail de son audit « le champ reason n'a pas de description »
    And acme-payments de payments-team, version 2.3.0, audit à 0 erreur et 2 avertissements
    And la recette d'acme-payments a vu passer l'identifiant « pay_31Fz9c » et le montant « 2500 », dont la passe n'a gardé que les comptes d'appels
    When l'agent de Karim, connecté pour checkout-team, lit l'index puis le Markdown d'acme-payments
    Then il n'y trouve ni le dictionnaire, ni la note de mémoire, ni les règles d'équipe, ni le skill, ni le détail d'audit de payments-team, ni valeur brute de trafic
    And il y lit seulement le résumé d'audit « 0 erreur · 2 avertissements »
