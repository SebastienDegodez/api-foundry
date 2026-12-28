# language: fr
@api-claims
Fonctionnalité: Revendiquer une API sans propriétaire, l'administrateur tranche
  Une équipe demande à devenir propriétaire d'une API que personne ne possède. L'administratrice de l'instance valide ou refuse.
  Valider affecte l'API à l'espace, ce qui clôt toutes les revendications de cette API ; une API qui reçoit un propriétaire autrement les clôt aussi.

  Contexte:
    Étant donné les espaces paiements et checkout
    Et que Claire et Paul sont Contributeurs de paiements, Léa Contributrice de checkout, Marc Lecteur de paiements
    Et api-stock, importée de acme/stock-api, sans propriétaire

  Scénario: AC-01 Une revendication attend une décision
    Quand Claire revendique api-stock pour paiements le 2027-01-12
    Alors Nadia lit « api-stock · paiements · demandée par Claire le 2027-01-12 »
    Et api-stock reste sans propriétaire
    Et paiements lit « Revendication déjà en cours »

  Scénario: AC-02 Une revendication validée donne l'API
    Étant donné la revendication d'api-stock par Claire pour paiements
    Quand Nadia la valide le 2027-01-13
    Alors api-stock appartient à paiements
    Et paiements lit « Validée par Nadia »
    Et Nadia ne lit aucune revendication
    Et le journal des affectations affiche « Nadia · 2027-01-13 · api-stock affectée à paiements »

  Scénario: AC-03 Une revendication refusée ne donne rien, et peut être refaite
    Étant donné la revendication d'api-stock par Claire pour paiements
    Quand Nadia la refuse
    Alors api-stock reste sans propriétaire
    Et paiements lit « Refusée par Nadia »
    Et Nadia ne lit aucune revendication
    Et Claire peut revendiquer api-stock pour paiements
    Quand Claire revendique api-stock pour paiements le 2027-01-14
    Alors Nadia lit « api-stock · paiements · demandée par Claire le 2027-01-14 »

  Scénario: AC-04 Une validation clôt les autres revendications
    Étant donné la revendication d'api-stock par Claire pour paiements
    Et la revendication d'api-stock par Léa pour checkout
    Alors Nadia lit « api-stock · paiements · demandée par Claire le 2027-01-12, api-stock · checkout · demandée par Léa le 2027-01-12 »
    Quand Nadia valide celle de checkout
    Alors api-stock appartient à checkout
    Et paiements lit « Close, api-stock appartient à une autre équipe »
    Et checkout lit « Validée par Nadia »
    Et Nadia ne lit aucune revendication

  Scénario: AC-05 Une seule revendication en cours par espace
    Étant donné la revendication d'api-stock par Claire pour paiements
    Alors Paul ne peut pas revendiquer api-stock pour paiements, et peut retirer la revendication
    Quand Paul tente de revendiquer api-stock pour paiements
    Alors il lit « Revendication déjà en cours »

  Scénario: Exemple 5 Toute personne qui peut revendiquer pour l'espace retire la revendication
    Étant donné la revendication d'api-stock par Claire pour paiements
    Quand Paul retire la revendication de paiements
    Alors Nadia ne lit aucune revendication

  Scénario: Exemple 6 Un Lecteur ne revendique pas et ne retire rien
    Alors Marc ne peut pas revendiquer api-stock pour paiements
    Quand Marc tente de revendiquer api-stock pour paiements
    Alors il est refusé car il est Lecteur
    Étant donné la revendication d'api-stock par Claire pour paiements
    Alors Marc ne peut pas revendiquer api-stock pour paiements
    Quand Marc tente de retirer la revendication de paiements
    Alors il lit que cette revendication n'attend plus de réponse
    Et Nadia lit « api-stock · paiements · demandée par Claire le 2027-01-12 »

  Scénario: Un droit « Modifier » sur la seule API ne suffit pas à engager l'espace
    Étant donné que Marc a reçu le droit « Modifier » sur la seule api-stock dans paiements
    Quand Marc tente de revendiquer api-stock pour paiements
    Alors il est refusé car il est Lecteur

  Scénario: Exemple 7 Une revendication retirée peut être refaite
    Étant donné la revendication d'api-stock par Claire pour paiements
    Quand Claire retire la revendication de paiements
    Alors Nadia ne lit aucune revendication
    Et paiements ne lit aucune revendication
    Quand Claire revendique api-stock pour paiements le 2027-01-14
    Alors Nadia lit « api-stock · paiements · demandée par Claire le 2027-01-14 »

  Plan du Scénario: Une affectation directe clôt les revendications en cours
    Étant donné la revendication d'api-stock par Claire pour paiements
    Et la revendication d'api-stock par Léa pour checkout
    Quand Nadia affecte directement api-stock à <espace>
    Alors paiements lit « <paiements> »
    Et checkout lit « <checkout> »
    Et Nadia ne lit aucune revendication

    Exemples:
      | espace    | paiements                                           | checkout                                            |
      | paiements | Close, api-stock vous appartient                    | Close, api-stock appartient à une autre équipe      |
      | checkout  | Close, api-stock appartient à une autre équipe      | Close, api-stock vous appartient                    |

  Scénario: Un dépôt rattaché clôt les revendications en cours
    Étant donné la revendication d'api-stock par Claire pour paiements
    Et la revendication d'api-stock par Léa pour checkout
    Quand Nadia rattache acme/stock-api à checkout
    Alors paiements lit « Close, api-stock appartient à une autre équipe »
    Et checkout lit « Close, api-stock vous appartient »
    Et Nadia ne lit aucune revendication

  Scénario: Une API importée d'un dépôt déjà rattaché clôt les revendications en cours
    Étant donné la revendication d'api-stock par Claire pour paiements
    Quand api-stock est importée de acme/checkout-api, que les réglages rattachent à checkout
    Alors paiements lit « Close, api-stock appartient à une autre équipe »
    Et Nadia ne lit aucune revendication

  Plan du Scénario: Une revendication close ne revit pas quand l'API perd de nouveau son propriétaire
    Étant donné la revendication d'api-stock par Claire pour paiements
    Et <reçue>
    Quand <perdue>
    Alors api-stock reste sans propriétaire
    Et Nadia ne lit aucune revendication
    Et paiements ne lit aucune revendication
    Et Claire peut revendiquer api-stock pour paiements

    Exemples:
      | reçue                                        | perdue                                           |
      | que Nadia affecte directement api-stock à checkout | Nadia retire l'affectation d'api-stock     |
      | que Nadia rattache acme/stock-api à checkout | Nadia détache acme/stock-api de checkout         |
      | que Nadia la valide le 2027-01-13            | Nadia retire l'affectation d'api-stock           |

  Scénario: Une revendication close ne revit pas quand l'API est importée d'un autre dépôt
    Étant donné la revendication d'api-stock par Claire pour paiements
    Et que Nadia rattache acme/stock-api à checkout
    Et api-stock, importée de acme/stock-neuf, sans propriétaire
    Alors api-stock reste sans propriétaire
    Et Nadia ne lit aucune revendication
    Et paiements ne lit aucune revendication
    Et Claire peut revendiquer api-stock pour paiements

  Scénario: Un refus n'est pas relu quand l'API, qui a eu un propriétaire, est importée d'un autre dépôt
    Étant donné la revendication d'api-stock par Claire pour paiements
    Et que Nadia la refuse
    Et que Nadia rattache acme/stock-api à checkout
    Et api-stock, importée de acme/stock-neuf, sans propriétaire
    Alors paiements ne lit aucune revendication

  Scénario: Un autre dépôt, sans aucune décision, ne clôt rien
    Étant donné la revendication d'api-stock par Claire pour paiements
    Et api-stock, importée de acme/stock-neuf, sans propriétaire
    Alors Nadia lit « api-stock · paiements · demandée par Claire le 2027-01-12 »

  Scénario: Les revendications se lisent dans l'ordre où elles ont été enregistrées, quoi que disent les horloges
    Quand Léa revendique api-stock pour checkout le 2027-01-12
    Et Nadia la refuse
    Et Claire revendique api-stock pour paiements le 2027-01-14
    Et Léa revendique api-stock pour checkout le 2027-01-13
    Alors Nadia lit « api-stock · paiements · demandée par Claire le 2027-01-14, api-stock · checkout · demandée par Léa le 2027-01-13 »

  Scénario: Un refus n'est plus lu une fois que l'API a reçu un propriétaire
    Étant donné la revendication d'api-stock par Claire pour paiements
    Quand Nadia la refuse
    Et Nadia affecte directement api-stock à paiements
    Alors paiements ne lit aucune revendication

  Scénario: Une API transférée après une validation n'est plus dite validée
    Étant donné la revendication d'api-stock par Claire pour paiements
    Quand Nadia la valide le 2027-01-13
    Et Nadia affecte directement api-stock à checkout
    Alors paiements lit « Close, api-stock appartient à une autre équipe »

  Scénario: Une décision sur une autre API ou un autre dépôt ne clôt rien
    Étant donné api-devis, importée de acme/devis-api, sans propriétaire
    Et la revendication d'api-stock par Claire pour paiements
    Quand Nadia affecte directement api-devis à checkout
    Et Nadia rattache acme/devis-api à checkout
    Alors Nadia lit « api-stock · paiements · demandée par Claire le 2027-01-12 »

  Scénario: Une décision d'avant la revendication ne la clôt pas
    Étant donné que Nadia affecte directement api-stock à checkout
    Et que Nadia retire l'affectation d'api-stock
    Et que Nadia rattache acme/stock-api à checkout
    Et que Nadia détache acme/stock-api de checkout
    Quand Claire revendique api-stock pour paiements le 2027-01-12
    Alors Nadia lit « api-stock · paiements · demandée par Claire le 2027-01-12 »

  Plan du Scénario: Une API reçue pendant que Nadia valide n'est pas reprise
    Étant donné la revendication d'api-stock par Claire pour paiements
    Et pendant que la décision s'enregistre, <entre-temps>
    Quand Nadia tente de la valider
    Alors elle lit que cette revendication n'attend plus de réponse
    Et api-stock <après>

    Exemples:
      | entre-temps                                  | après                    |
      | Nadia rattache acme/stock-api à checkout     | appartient à checkout    |
      | Nadia rattache puis détache acme/stock-api   | reste sans propriétaire  |

  Plan du Scénario: Une revendication déjà tranchée ou retirée n'attend plus de réponse
    Étant donné la revendication d'api-stock par Claire pour paiements
    Et <tranchée>
    Quand Nadia tente de la <réponse>
    Alors elle lit que cette revendication n'attend plus de réponse

    Exemples:
      | tranchée                                     | réponse |
      | que Nadia la refuse                          | valider |
      | que Nadia la valide le 2027-01-13            | refuser |
      | que Claire retire la revendication de paiements | valider |
      | que Nadia affecte directement api-stock à checkout | refuser |

  Scénario: Une revendication qui n'attend plus ne se retire pas, ni celle d'un autre espace
    Étant donné la revendication d'api-stock par Claire pour paiements
    Quand Léa tente de retirer la revendication de paiements
    Alors elle lit que cette revendication n'attend plus de réponse
    Quand Nadia affecte directement api-stock à checkout
    Et Claire tente de retirer la revendication de paiements
    Alors elle lit que cette revendication n'attend plus de réponse

  Scénario: Nadia lit les partenaires de l'API avant de valider, qui y ont de nouveau accès
    Étant donné api-stock ouverte à Lumen Bank
    Et la revendication d'api-stock par Claire pour paiements
    Alors Nadia lit que valider ouvre api-stock à Lumen Bank
    Quand Nadia tente de la valider
    Alors elle lit « Ouverte à Lumen Bank : cet accès suit l'API »
    Et api-stock reste sans propriétaire
    Quand Nadia la valide, ayant lu Lumen Bank
    Alors api-stock appartient à paiements

  Scénario: Un partenaire arrivé depuis la lecture est demandé à son tour
    Étant donné api-stock ouverte à Lumen Bank
    Et la revendication d'api-stock par Claire pour paiements
    Et pendant que la décision s'enregistre, api-stock s'ouvre à Nordia
    Quand Nadia tente de la valider, ayant lu Lumen Bank
    Alors elle lit « Ouverte à Lumen Bank, Nordia : cet accès suit l'API »

  Plan du Scénario: Seule une API sans propriétaire se revendique
    Étant donné <api>
    Quand Claire tente de revendiquer <nom> pour paiements
    Alors elle lit « <refus> »
    Et Claire ne peut pas revendiquer <nom> pour paiements

    Exemples:
      | api                                                              | nom         | refus                                           |
      | api-facture, importée de acme/checkout-api                       | api-facture | api-facture appartient déjà à une équipe        |
      | api-perdue, dont l'importeur a perdu le lien à acme/checkout-api | api-perdue  | (propriétaire inconnu)                          |
      | aucune autre API                                                 | api-absente | Le catalogue n'a aucune API api-absente         |
      | api-secrete, importée de acme/secret-api, privée                 | api-secrete | Le catalogue n'a aucune API api-secrete         |
      | api-cachee, importée de acme/checkout-api, privée                | api-cachee  | Le catalogue n'a aucune API api-cachee          |
      | api-trafic, sans contrat, proposée par checkout                  | api-trafic  | Le catalogue n'a aucune API api-trafic          |

  Scénario: Une API devenue privée à une autre équipe ne dit plus rien de la revendication
    Étant donné la revendication d'api-stock par Claire pour paiements
    Quand Nadia la refuse
    Et api-stock devient privée
    Alors paiements ne lit aucune revendication

  Scénario: Une revendication attend tant que le propriétaire est inconnu, et ne se valide pas
    Étant donné la revendication d'api-stock par Claire pour paiements
    Quand api-stock perd le lien à acme/checkout-api
    Alors Nadia lit « api-stock · paiements · demandée par Claire le 2027-01-12 »
    Quand Nadia tente de la valider
    Alors elle lit « (propriétaire inconnu) »

  Scénario: Une API que le catalogue n'a plus ne se valide pas, sa revendication se refuse
    Étant donné la revendication d'api-stock par Claire pour paiements
    Quand api-stock disparaît du catalogue
    Et Nadia tente de la valider
    Alors elle lit « Le catalogue n'a aucune API api-stock »
    Quand Nadia la refuse
    Alors Nadia ne lit aucune revendication

  Scénario: Un espace disparu ne reçoit rien
    Étant donné la revendication d'api-stock par Claire pour paiements
    Quand Foundry ne connaît plus l'espace paiements
    Et Nadia tente de la valider
    Alors elle lit « Foundry ne connaît aucun espace paiements »
    Et api-stock reste sans propriétaire

  Plan du Scénario: Seule une personne connectée à la page web revendique ou retire
    Étant donné la revendication d'api-stock par Léa pour checkout
    Quand Claire tente de revendiquer api-stock pour paiements <moyen>
    Alors elle est refusée car il faut une personne connectée à la page web
    Et Claire ne peut pas revendiquer api-stock pour paiements <moyen>
    Quand Léa tente de retirer la revendication de checkout <moyen>
    Alors elle est refusée car il faut une personne connectée à la page web

    Exemples:
      | moyen                             |
      | avec un jeton personnel           |
      | par un agent                      |
      | par un pipeline                   |
      | pour une entreprise partenaire    |
      | sans adresse vérifiée             |

  Plan du Scénario: Seule une administratrice de l'instance connectée à la page web tranche
    Étant donné la revendication d'api-stock par Claire pour paiements
    Quand <qui> tente de la <réponse> <moyen>
    Alors elle est refusée car <raison>
    Et Nadia lit « api-stock · paiements · demandée par Claire le 2027-01-12 »

    Exemples:
      | qui   | réponse | moyen              | raison                                        |
      | Claire | valider | depuis la page web | elle n'administre pas l'instance              |
      | Claire | refuser | depuis la page web | elle n'administre pas l'instance              |
      | Nadia | valider | par un agent       | elle n'administre pas l'instance              |
      | Nadia | refuser | par un agent       | elle n'administre pas l'instance              |
      | Nadia | valider | sans adresse vérifiée | il faut une personne connectée à la page web |
      | Nadia | refuser | sans adresse vérifiée | il faut une personne connectée à la page web |

  Scénario: Les revendications et leur état ne se lisent que par ceux qu'elles regardent
    Étant donné la revendication d'api-stock par Claire pour paiements
    Quand Claire tente de lire les revendications de l'instance
    Alors elle est refusée car elle n'administre pas l'instance
    Quand Léa tente de lire la revendication d'api-stock par paiements
    Alors elle est refusée car elle n'est pas de paiements
