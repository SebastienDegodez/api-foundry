@partner-client-generation
Feature: Un développeur d'une entreprise partenaire génère le client des opérations qui lui sont ouvertes

  Léa, développeuse de Lumen Bank, génère avec « foundry client generate » le client typé d'acme-payments (FR-601, FR-607,
  FR-401). La seule source est le document que la passe écrit pour son entreprise, dont le contrat ne tient que ce qui lui est
  ouvert : ni internalRiskScore ni methods.delete, que payments-team masque aux partenaires, ni le nom d'une équipe ou d'un
  dépôt. Ce qui est masqué, fermé ou inexistant est refusé de la même façon, avant que Kiota ne soit lancé. L'adresse par
  défaut du client est celle du mock dédié à Lumen Bank.

  Background:
    Given payments-team tient acme-payments 2.3.0 dans payments-platform, sous la licence « Conditions partenaires Acme »
    And payments-team masque aux partenaires le champ internalRiskScore de payments.get et l'opération methods.delete
    And acme-payments est ouverte à Lumen Bank, et la passe a écrit le document de Lumen Bank

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Le client de payments.get est généré du contrat ouvert à Lumen Bank, sans champ masqué ni nom interne
    When Léa prépare le client « acme-payments » avec les opérations « payments.get »
    Then Kiota reçoit acme-payments 2.3.0 et ne génère que « /payments/{paymentId}#GET »
    And Kiota lit le contrat dans « src/Generated/AcmePayments-2.3.0.openapi.yaml »
    And la réponse de payments.get a les champs « paymentId, amount »
    And rien de ce que Kiota reçoit ne contient « internalRiskScore », « methods.delete », « payments-team » ni « payments-platform »

  @AC-02 @error
  Scenario Outline: S2_Une opération masquée est refusée comme une opération qui n'existe pas
    When Léa prépare le client « acme-payments » avec les opérations « <opération> »
    Then la préparation est refusée car le contrat n'a pas « <opération> », et rien n'est confié à Kiota

    Examples:
      | opération      |
      | methods.delete |
      | methods.purge  |

  @AC-02 @error
  Scenario Outline: S3_Une API qui n'est pas ouverte à l'entreprise est refusée comme une API qui n'existe pas
    Given <cas>
    When Léa prépare le client « <api> » avec les opérations « payments.get »
    Then la préparation est refusée car le catalogue n'a pas d'API « <api> », et rien n'est confié à Kiota

    Examples:
      | cas                                                                          | api              |
      | payments-team a refermé acme-payments à Lumen Bank et la passe est repassée   | acme-payments    |
      | payments-team vient de refermer acme-payments à Lumen Bank                    | acme-payments    |
      | payments-team vient de rendre acme-payments privée                            | acme-payments    |
      | payments-team a rendu acme-payments privée et la passe est repassée           | acme-payments    |
      | aucune passe n'a encore écrit le document de Lumen Bank                       | acme-payments    |
      | acme-payments est ouverte à Lumen Bank, et la passe a écrit le document de Lumen Bank | acme-inexistante |

  @AC-01 @error
  Scenario Outline: S4_Tant que le contrat ouvert n'est pas écrit après la dernière décision, la génération attend
    Given <cas>
    When Léa prépare le client « acme-payments » avec les opérations « payments.get »
    Then la préparation est refusée car le contrat ouvert à Lumen Bank est en préparation, et rien n'est confié à Kiota

    Examples:
      | cas                                                                         |
      | payments-team vient de masquer refunds.create, et la passe n'est pas repassée |
      | le contrat ouvert à Lumen Bank n'a pas encore été écrit                     |
      | le contrat ouvert à Lumen Bank n'est pas écrit et la déclaration du dépôt bac à sable ne se lit plus |

  @AC-01 @error
  Scenario: S5_Une personne interne n'a pas de contrat partenaire
    When Karim, de checkout-team, demande le contrat partenaire d'acme-payments
    Then la demande est refusée car Karim n'est d'aucune entreprise partenaire

  @AC-03 @happy-path
  Scenario Outline: S6_L'adresse par défaut du client est celle du mock dédié à Lumen Bank
    Given l'adresse des mocks <réglage>
    When Léa prépare le client « acme-payments » avec les opérations « refunds.create »
    Then la seule adresse du contrat est « <adresse> »

    Examples:
      | réglage                                                              | adresse                                                                  |
      | pour les partenaires est réglée à « https://sandbox.acme.example »   | https://sandbox.acme.example/rest/acme-payments--lumen-bank/2.3.0        |
      | n'est réglée que pour le portail, à « https://microcks.acme.test/ »  | https://microcks.acme.test/rest/acme-payments--lumen-bank/2.3.0          |

  @AC-03 @error
  Scenario Outline: S7_Sans adresse de Microcks à donner à un partenaire, le client n'est pas généré
    Given l'adresse des mocks <réglage>
    When Léa prépare le client « acme-payments » avec les opérations « refunds.create »
    Then la préparation est refusée car Foundry ne connaît aucune adresse de Microcks

    Examples:
      | réglage                                                                            |
      | n'est pas réglée                                                                   |
      | n'est réglée que pour Foundry, à « http://microcks.payments-team.svc:8080 »        |
      | n'est réglée que pour le portail, à « https://lea:secret@microcks.acme.test »      |
      | n'est réglée que pour le portail, à « https://microcks.acme.test?q=1 »             |
      | n'est réglée que pour le portail, à « https://microcks.acme.test#mocks »           |
      | n'est réglée que pour le portail, à « ftp://microcks.acme.test »                   |

  @AC-01 @happy-path
  Scenario: S8_Le verrou redonne le même contrat à Lumen Bank
    Given le verrou de Léa désigne « ../AcmePayments-2.3.0.openapi.yaml » avec le filtre « /payments/{paymentId}#GET »
    When Léa prépare de nouveau le client « acme-payments »
    Then Kiota reçoit acme-payments 2.3.0 et ne génère que « /payments/{paymentId}#GET »

  @AC-01 @error
  Scenario Outline: S9_Une version que Lumen Bank ne lit pas est refusée, et --update passe à celle en vigueur
    Given le verrou de Léa désigne « ../AcmePayments-<version>.openapi.yaml » avec le filtre « /payments/{paymentId}#GET »
    When Léa prépare de nouveau le client « acme-payments »
    Then la préparation est refusée car acme-payments <version> n'est plus servie, et rien n'est confié à Kiota
    When Léa met à jour le client « acme-payments »
    Then Kiota reçoit acme-payments 2.3.0 et ne génère que « /payments/{paymentId}#GET »

    Examples:
      | version |
      | 2.2.0   |
      | 9.9.9   |

  @AC-02 @error
  Scenario: S10_Une opération du verrou masquée depuis est refusée comme une opération retirée
    Given le verrou de Léa désigne « ../AcmePayments-2.3.0.openapi.yaml » avec le filtre « /methods/{methodId}#DELETE »
    When Léa met à jour le client « acme-payments »
    Then la préparation est refusée car le contrat n'a plus « /methods/{methodId}#DELETE », et rien n'est confié à Kiota

  @AC-04 @happy-path
  Scenario: S11_Léa lit la licence du contrat
    When Léa ouvre la page d'acme-payments
    Then la page donne la licence « Conditions partenaires Acme » et son adresse « https://acme.example/conditions-partenaires »

  @AC-04 @error
  Scenario Outline: S12_Une licence absente, ou qui nomme ce que Lumen Bank ne doit pas lire, n'est pas donnée
    Given <cas>
    When Léa ouvre la page d'acme-payments
    Then la page ne donne aucune licence

    Examples:
      | cas                                                                                                |
      | le contrat d'acme-payments n'a pas de licence, et la passe est repassée                            |
      | la licence du contrat est « Conditions de payments-team », et la passe est repassée                |
      | la licence du contrat est « Conditions de payments-platform », et la passe est repassée            |
      | la licence du contrat est « Conditions sauf internalRiskScore », et la passe est repassée          |
      | l'adresse de la licence est « https://acme.example/payments-team/licence », et la passe est repassée |
      | les noms des équipes ne se lisent plus, et la passe est repassée                                   |

  @AC-04 @error
  Scenario Outline: S13_Une adresse de licence qui ne se suit pas en https n'est pas donnée
    Given l'adresse de la licence est « <adresse> », et la passe est repassée
    When Léa ouvre la page d'acme-payments
    Then la page donne la licence « Conditions partenaires Acme » sans adresse

    Examples:
      | adresse                              |
      | http://acme.example/conditions       |
      | javascript:alert(1)                  |
      | https://lea:secret@acme.example/     |
      | /conditions-partenaires              |

  @AC-04 @error
  Scenario Outline: S14_payments-team apprend qu'une licence qui nomme ce qu'elle masque est retenue, outre les textes du contrat qui la nomment
    Given la licence du contrat est « <licence> », et la passe est repassée
    When Inès, administratrice de payments-team, lit les partenaires d'acme-payments
    Then elle lit que <retenus> textes sont retenus

    Examples:
      | licence                           | retenus |
      | Conditions générales              | 2       |
      | Conditions sauf internalRiskScore | 3       |

  @AC-03 @error
  Scenario Outline: S15_Une adresse des mocks pour les partenaires qui ne peut pas servir arrête le démarrage
    When l'adresse des mocks pour les partenaires est lue avec « <adresse> »
    Then le démarrage s'arrête en nommant « foundry.microcks.partners-url » sans répéter l'adresse

    Examples:
      | adresse                                |
      | sandbox.acme.example                   |
      | ftp://sandbox.acme.example             |
      | https://lea:secret@sandbox.acme.example |
      | https://sandbox.acme.example?q=1       |

  @AC-01 @error
  Scenario Outline: S16_Quand aucun contrat ne sera écrit, Léa n'est pas invitée à attendre
    Given <cas>
    When Léa prépare le client « acme-payments » avec les opérations « payments.get »
    Then la préparation est refusée car aucun contrat ouvert à Lumen Bank ne viendra, et rien n'est confié à Kiota

    Examples:
      | cas                                                        |
      | aucun dépôt bac à sable n'est déclaré                      |
      | payments-team masque toutes les opérations d'acme-payments |

  @AC-02 @error
  Scenario: S17_Sans pouvoir relire les visibilités, le contrat n'est pas servi
    Given le journal des visibilités ne se lit plus
    When Léa prépare le client « acme-payments » avec les opérations « payments.get »
    Then la préparation échoue faute de lire les visibilités, et rien n'est confié à Kiota

  @AC-01 @type-names @happy-path
  Scenario: S18_Le client garde les vrais noms des types, qu'un masque soit posé ou levé sur une autre opération
    When Léa prépare le client « acme-payments » avec les opérations « refunds.create »
    Then refunds.create reçoit un « RefundRequest » et répond un « Refund »
    When payments-team rend internalRiskScore aux partenaires, et la passe est repassée
    And Léa prépare le client « acme-payments » avec les opérations « refunds.create »
    Then refunds.create reçoit un « RefundRequest » et répond un « Refund »
    And payments.get répond un « Payment »

  @AC-01 @type-names @edge-case
  Scenario: S19_Masquer la seule opération qui rend un type ne renomme pas les types qui en citent le nom
    Given le contrat d'acme-payments nomme « PaymentRefund » la réponse de refunds.create, et la passe est repassée
    When payments-team masque l'opération payments.get aux partenaires, et la passe est repassée
    And Léa prépare le client « acme-payments » avec les opérations « refunds.create »
    Then refunds.create reçoit un « RefundRequest » et répond un « PaymentRefund »

  @AC-01 @type-names @edge-case
  Scenario: S20_Un type qui cite un schéma qu'une opération masquée est seule à rendre prend le nom de sa place
    Given le contrat d'acme-payments nomme « ExposureRefund » la réponse de refunds.create, et la passe est repassée
    And le contrat d'acme-payments nomme « Exposure » la réponse de payments.get, et la passe est repassée
    When Léa prépare le client « acme-payments » avec les opérations « refunds.create »
    Then refunds.create reçoit un « RefundRequest » et répond un « ExposureRefund »
    When payments-team masque l'opération payments.get aux partenaires, et la passe est repassée
    And Léa prépare le client « acme-payments » avec les opérations « refunds.create »
    Then refunds.create reçoit un « RefundRequest » et répond un « Schema_RefundsCreateResponse201 »

  @AC-01 @type-names @internal-names @edge-case
  Scenario: S21_Le verbe d'une opération n'excuse pas un nom interne
    Given le dépôt « acme/post » est rattaché à payments-team
    And le contrat d'acme-payments nomme « PostRefund » la réponse de refunds.create, et la passe est repassée
    When Léa prépare le client « acme-payments » avec les opérations « refunds.create »
    Then refunds.create reçoit un « RefundRequest » et répond un « Schema_RefundsCreateResponse201 »
