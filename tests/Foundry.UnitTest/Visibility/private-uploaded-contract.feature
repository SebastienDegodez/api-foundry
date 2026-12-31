@private-uploaded-contract
Feature: Un contrat envoyé au nom d'une API privée ne la révèle pas

  Une API privée n'existe pas pour les autres équipes, aussi quand elles envoient un contrat à son nom : Foundry leur répond
  comme pour un nom que personne n'a pris. Une API interne reste refusée en nommant son équipe, et l'équipe propriétaire
  travaille comme avant.

  @AC-01 @walking-skeleton @edge-case
  Scenario Outline: S1_Karim reçoit au nom d'une API privée la même réponse que pour une API que personne n'a prise
    Given Karim, membre de orders-team
    And « Fraud Scoring API » 1.0.0, privée, est de payments-team <rattachement>
    When Karim <demande> « Fraud Scoring API » 1.0.0, puis « Unknown API » 1.0.0
    Then il reçoit pour « Fraud Scoring API » la même réponse que pour « Unknown API »
    And rien, dans cette réponse, ne nomme payments-team

    Examples:
      | rattachement                       | demande                                                   |
      | par son dépôt                      | envoie le contrat de                                      |
      | par son dépôt                      | désigne dans son dépôt le contrat de                      |
      | par son dépôt                      | envoie avec ses scénarios le contrat de                   |
      | par son dépôt                      | fait combler par l'IA les manques du contrat de           |
      | par son dépôt                      | envoie avec un document Arazzo le contrat de              |
      | par son dépôt                      | compose les workflows des scénarios du contrat de         |
      | par son dépôt                      | compose les workflows du trafic du contrat de             |
      | par affectation d'un administrateur | envoie le contrat de                                     |

  @AC-02 @error-case
  Scenario: S2_Karim est refusé au nom d'une API interne de payments-team
    Given Karim, membre de orders-team
    And « Payments API » 1.0.0, interne, est de payments-team par son dépôt
    When Karim envoie le contrat de « Payments API » 1.0.0
    Then Foundry refuse : « Payments API » appartient à payments-team

  @AC-03 @happy-path
  Scenario: S3_Inès obtient la proposition d'exemples de son API privée
    Given Inès, membre de payments-team
    And « Fraud Scoring API » 1.0.0, privée, est de payments-team par son dépôt
    When Inès envoie le contrat de « Fraud Scoring API » 1.0.0
    Then la proposition d'exemples de « Fraud Scoring API » 1.0.0 est créée

  @AC-04 @edge-case
  Scenario Outline: S4_Karim mène au bout sa proposition sur une API privée comme sur une API que personne n'a prise
    Given Karim, membre de orders-team
    And « Fraud Scoring API » 1.0.0, privée, est de payments-team <rattachement>
    When Karim <demande> « Fraud Scoring API » 1.0.0, puis « Unknown API » 1.0.0
    Then il reçoit pour « Fraud Scoring API » la même réponse que pour « Unknown API »
    And rien, dans cette réponse, ne nomme payments-team

    Examples:
      | rattachement                        | demande                                                        |
      | par affectation d'un administrateur | ouvre la pull request d'une proposition sur                    |
      | par affectation d'un administrateur | laisse Foundry fusionner la pull request d'une proposition sur |
      | par son dépôt                       | lit les exemples livrés de                                     |

  @AC-05 @error-case
  Scenario Outline: S5_Karim, membre aussi de l'équipe propriétaire, est refusé depuis son autre espace
    Given Karim, membre de orders-team et de payments-team
    And « Fraud Scoring API » 1.0.0, privée, est de payments-team par affectation d'un administrateur
    When Karim <demande> « Fraud Scoring API » 1.0.0
    Then Foundry refuse : « Fraud Scoring API » appartient à payments-team

    Examples:
      | demande                                     |
      | envoie le contrat de                        |
      | ouvre la pull request d'une proposition sur |

  @AC-03 @happy-path
  Scenario: S6_Inès voit dans Microcks les exemples livrés de son API privée
    Given Inès, membre de payments-team
    And « Fraud Scoring API » 1.0.0, privée, est de payments-team par son dépôt
    When Inès lit les exemples livrés de « Fraud Scoring API » 1.0.0
    Then l'exemple livré est présent dans Microcks
