# language: fr
@other-team-validation
Fonctionnalité: Une personne d'une autre équipe valide une revendication
  Quand une seule équipe revendique une API, une personne qui peut modifier un autre espace la valide, sans attendre l'administratrice de
  l'instance. Personne de l'équipe qui revendique ne la valide, et refuser reste à l'administratrice, qui peut désactiver l'option.

  Contexte:
    Étant donné que Claire est Contributrice de paiements, Léa Contributrice de checkout, Paul Administrateur de livraison, Marc Lecteur de checkout
    Et que Karim est Contributeur de checkout et de paiements
    Et api-stock sans propriétaire

  Scénario: AC-01 Une autre équipe valide
    Étant donné la revendication d'api-stock par Claire pour paiements
    Alors Léa lit à valider « api-stock · paiements · 2027-01-12 »
    Quand Léa la valide le 2027-01-13
    Alors api-stock appartient à paiements
    Et paiements lit « Validée par Léa »
    Et Léa ne lit rien à valider
    Et Nadia ne lit aucune revendication
    Et le journal des affectations affiche « Léa · 2027-01-13 · api-stock affectée à paiements »
    Et l'affectation est annoncée comme une affectation directe

  Scénario: AC-01 L'Administrateur d'un autre espace valide aussi
    Étant donné la revendication d'api-stock par Claire pour paiements
    Quand Paul la valide le 2027-01-13
    Alors paiements lit « Validée par Paul »

  Scénario: AC-02 Un membre de l'équipe qui revendique ne valide pas
    Étant donné la revendication d'api-stock par Claire pour paiements
    Alors Karim lit à valider « api-stock · paiements · 2027-01-12 : Vous êtes membre de l'équipe qui revendique »
    Quand Karim tente de la valider
    Alors il lit « Vous êtes membre de l'équipe qui revendique »
    Et api-stock reste sans propriétaire

  Plan du Scénario: AC-02 Être membre suffit, quel que soit le rôle et par quelque groupe que ce soit
    Étant donné la revendication d'api-stock par Claire pour paiements
    Et que <qui>
    Quand Léa tente de la valider
    Alors elle lit « Vous êtes membre de l'équipe qui revendique »

    Exemples:
      | qui                                                             |
      | Léa devient Lectrice de paiements                               |
      | Léa entre dans un groupe Lecteur de paiements                   |
      | Léa entre dans un groupe Contributeur de paiements              |

  Scénario: L'appartenance est lue au moment de la validation, pas de la revendication
    Étant donné la revendication d'api-stock par Claire pour paiements
    Et que Karim quitte paiements
    Alors Karim lit à valider « api-stock · paiements · 2027-01-12 »
    Quand Karim la valide le 2027-01-13
    Alors api-stock appartient à paiements

  Scénario: Qui a fait la revendication ne la valide jamais, même après avoir quitté l'équipe
    Étant donné la revendication d'api-stock par Karim pour paiements
    Et que Karim quitte paiements
    Alors Karim lit à valider « api-stock · paiements · 2027-01-12 : Vous avez fait cette revendication : une autre personne la valide »
    Quand Karim tente de la valider
    Alors il lit « Vous avez fait cette revendication : une autre personne la valide »
    Et api-stock reste sans propriétaire
    Quand Léa la valide le 2027-01-13
    Alors api-stock appartient à paiements

  Scénario: AC-03 Karim, membre d'une des deux équipes qui revendiquent, lit aussi qu'un administrateur tranche
    Étant donné la revendication d'api-stock par Claire pour paiements
    Et la revendication d'api-stock par Paul pour livraison
    Alors Karim lit à valider « api-stock · paiements · 2027-01-12 : Plusieurs équipes la revendiquent, un administrateur tranche, api-stock · livraison · 2027-01-12 : Plusieurs équipes la revendiquent, un administrateur tranche »

  Scénario: AC-03 Plusieurs revendications reviennent à l'administrateur
    Étant donné la revendication d'api-stock par Claire pour paiements
    Et la revendication d'api-stock par Paul pour livraison
    Alors Léa lit à valider « api-stock · paiements · 2027-01-12 : Plusieurs équipes la revendiquent, un administrateur tranche, api-stock · livraison · 2027-01-12 : Plusieurs équipes la revendiquent, un administrateur tranche »
    Quand Léa tente de la valider
    Alors elle lit « Plusieurs équipes la revendiquent, un administrateur tranche »
    Quand Léa tente de valider celle de paiements
    Alors elle lit « Plusieurs équipes la revendiquent, un administrateur tranche »
    Et api-stock reste sans propriétaire

  Scénario: AC-03 Une seule revendication qui attend encore se valide de nouveau
    Étant donné la revendication d'api-stock par Paul pour livraison
    Et que Nadia la refuse
    Et la revendication d'api-stock par Claire pour paiements
    Quand Léa la valide le 2027-01-13
    Alors api-stock appartient à paiements

  Scénario: Une revendication d'une autre API ne compte pas
    Étant donné api-devis sans propriétaire
    Et la revendication d'api-devis par Paul pour livraison
    Et la revendication d'api-stock par Claire pour paiements
    Quand Léa la valide le 2027-01-13
    Alors api-stock appartient à paiements

  Scénario: AC-04 L'administrateur peut désactiver l'option
    Alors l'option est active, sans aucune décision
    Étant donné la revendication d'api-stock par Claire pour paiements
    Quand Nadia désactive l'option le 2027-01-13
    Alors Léa ne lit rien à valider
    Et Nadia lit la revendication de paiements
    Quand Léa tente de la valider
    Alors elle lit « Seul un administrateur de l'instance valide les revendications »
    Et api-stock reste sans propriétaire
    Et le journal de l'option affiche « Nadia · 2027-01-13 · désactivée »
    Quand Nadia active l'option le 2027-01-14
    Alors Léa lit à valider « api-stock · paiements · 2027-01-12 »
    Et le journal de l'option affiche « Nadia · 2027-01-14 · activée, Nadia · 2027-01-13 · désactivée »

  Scénario: Décider ce qui tient déjà ne s'inscrit pas au journal
    Quand Nadia active l'option le 2027-01-13
    Et Nadia ne change rien à l'option
    Alors l'option est active, sans aucune décision

  Plan du Scénario: Seule une administratrice de l'instance connectée à la page web change l'option
    Quand <qui> tente de désactiver l'option <moyen>
    Alors le changement est refusé car <raison>
    Et l'option est active, sans aucune décision

    Exemples:
      | qui   | moyen              | raison                                       |
      | Paul  | depuis la page web | il faut administrer l'instance               |
      | Nadia | par un agent       | il faut administrer l'instance               |
      | Nadia | sans adresse vérifiée | il faut une personne connectée à la page web |

  Scénario: L'option ne se lit que par une administratrice de l'instance
    Quand Léa tente de lire l'option
    Alors le changement est refusé car il faut administrer l'instance

  Scénario: Un Lecteur ne lit rien à valider et ne valide pas
    Étant donné la revendication d'api-stock par Claire pour paiements
    Alors Marc ne lit rien à valider
    Quand Marc tente de la valider
    Alors il lit « Il faut être Contributeur ou Administrateur d'une autre équipe »
    Et api-stock reste sans propriétaire

  Plan du Scénario: Un groupe du fournisseur dont Foundry ne sait rien ne donne le droit de valider à personne
    Étant donné la revendication d'api-stock par Claire pour paiements
    Et que <qui> porte le groupe <groupe>
    Alors <qui> ne lit rien à valider
    Quand <qui> tente de la valider
    Alors il lit « Il faut être Contributeur ou Administrateur d'une autre équipe »
    Et api-stock reste sans propriétaire

    Exemples: un Lecteur de checkout, puis une personne sans aucun rôle
      | qui  | groupe            |
      | Marc | tous-employes     |
      | Omar | tous-employes     |
      | Omar | equipe-paiements  |

  Plan du Scénario: Le groupe d'un espace que Foundry connaît par ses propres données ou réglages suffit
    Étant donné la revendication d'api-stock par Claire pour paiements
    Et <connu>
    Et que Omar porte le groupe <groupe>
    Quand Omar la valide le 2027-01-13
    Alors api-stock appartient à paiements

    Exemples:
      | groupe    | connu                                             |
      | livraison | un réglage qui rattache un dépôt à livraison      |
      | devis     | l'espace devis créé par Nadia                     |
      | checkout  | des rôles donnés dans checkout                    |
      | facture   | api-facture affectée à facture par Nadia          |

  Scénario: Un droit « Modifier » sur une seule API ne suffit pas à valider
    Étant donné la revendication d'api-stock par Claire pour paiements
    Et que Marc a reçu le droit « Modifier » sur la seule api-stock dans checkout
    Alors Marc ne lit rien à valider
    Quand Marc tente de la valider
    Alors il lit « Il faut être Contributeur ou Administrateur d'une autre équipe »

  Scénario: Qui n'est que de l'équipe qui revendique ne lit pas sa propre revendication à valider
    Étant donné la revendication d'api-stock par Claire pour paiements
    Alors Claire ne lit rien à valider
    Quand Claire tente de la valider
    Alors elle lit « Vous êtes membre de l'équipe qui revendique »

  Scénario: Refuser reste à l'administratrice de l'instance
    Étant donné la revendication d'api-stock par Claire pour paiements
    Quand Léa tente de la refuser
    Alors le changement est refusé car il faut administrer l'instance

  Plan du Scénario: Ce qui n'est pas une personne connectée à la page web ne lit rien et ne valide rien
    Étant donné la revendication d'api-stock par Claire pour paiements
    Alors Léa ne lit rien à valider <moyen>
    Quand Léa tente de la valider <moyen>
    Alors le changement est refusé car il faut une personne connectée à la page web
    Et api-stock reste sans propriétaire

    Exemples:
      | moyen                          |
      | avec un jeton personnel        |
      | par un agent                   |
      | par un pipeline                |
      | pour une entreprise partenaire |
      | sans adresse vérifiée          |

  Scénario: Des partenaires liraient de nouveau l'API, un administrateur tranche, sans que Léa lise lesquels
    Étant donné api-stock ouverte à Lumen Bank
    Et la revendication d'api-stock par Claire pour paiements
    Alors Léa lit à valider « api-stock · paiements · 2027-01-12 : Un administrateur de l'instance tranche : la valider montrerait de nouveau l'API hors de l'entreprise »
    Quand Léa tente de la valider
    Alors elle lit « Un administrateur de l'instance tranche : la valider montrerait de nouveau l'API hors de l'entreprise »
    Et api-stock reste sans propriétaire

  Scénario: Des personnes non connectées liraient de nouveau l'API, un administrateur tranche, avec le même motif
    Étant donné api-stock ouverte aux personnes non connectées
    Et la revendication d'api-stock par Claire pour paiements
    Alors Léa lit à valider « api-stock · paiements · 2027-01-12 : Un administrateur de l'instance tranche : la valider montrerait de nouveau l'API hors de l'entreprise »
    Quand Léa tente de la valider
    Alors elle lit « Un administrateur de l'instance tranche : la valider montrerait de nouveau l'API hors de l'entreprise »
    Et api-stock reste sans propriétaire
    Quand Nadia la valide
    Alors paiements lit « Validée par Nadia »

  Plan du Scénario: Ce qui arrive entre la lecture et la validation est vu
    Étant donné la revendication d'api-stock par Claire pour paiements
    Et pendant que la validation s'enregistre, <entre-temps>
    Quand Léa tente de la valider
    Alors elle lit « <refus> »
    Et api-stock reste sans propriétaire

    Exemples:
      | entre-temps                       | refus                                                                                                               |
      | livraison revendique api-stock    | Plusieurs équipes la revendiquent, un administrateur tranche                                                       |
      | Nadia désactive l'option          | Seul un administrateur de l'instance valide les revendications                                                     |
      | api-stock s'ouvre à Lumen Bank    | Un administrateur de l'instance tranche : la valider montrerait de nouveau l'API hors de l'entreprise                                                        |
      | api-stock s'ouvre à tous          | Un administrateur de l'instance tranche : la valider montrerait de nouveau l'API hors de l'entreprise                 |
      | Léa entre dans paiements          | Vous êtes membre de l'équipe qui revendique                                                                        |
      | Léa perd son rôle dans checkout   | Il faut être Contributeur ou Administrateur d'une autre équipe                                                     |
      | Claire retire la revendication    | Cette revendication n'attend plus de réponse : quelqu'un l'a tranchée ou retirée, ou l'API a reçu un propriétaire      |

  Plan du Scénario: Une API dont Léa ne lit rien ne se montre pas, et sa revendication répond comme une qui n'attend plus
    Étant donné la revendication d'api-stock par Claire pour paiements
    Quand api-stock <devient>
    Alors Léa ne lit rien à valider
    Quand Léa tente de la valider
    Alors elle lit « Cette revendication n'attend plus de réponse : quelqu'un l'a tranchée ou retirée, ou l'API a reçu un propriétaire »

    Exemples:
      | devient                                    |
      | devient privée                             |
      | est supprimée du catalogue de Foundry      |
      | disparaît du catalogue                     |
      | perd le lien à son dépôt                   |

  Scénario: Un espace que Foundry ne connaît plus ne reçoit rien, et sa revendication ne s'affiche pas
    Étant donné que Omar porte le groupe tous-employes
    Et la revendication d'api-stock par Omar pour tous-employes
    Alors Léa lit à valider « api-stock · tous-employes · 2027-01-12 »
    Quand Foundry ne connaît plus l'espace tous-employes
    Alors Léa ne lit rien à valider
    Quand Léa tente de la valider
    Alors elle lit « Foundry ne connaît aucun espace tous-employes »
    Et api-stock reste sans propriétaire

  Plan du Scénario: Une option qui ne se lit plus ne laisse valider que l'administratrice
    Étant donné la revendication d'api-stock par Claire pour paiements
    Et que Nadia désactive l'option le 2027-01-12
    Quand <abîmé>
    Alors Léa ne peut pas lire ce qui est à valider
    Quand Léa tente de la valider
    Alors elle lit « Foundry ne peut pas lire qui valide les revendications : seul un administrateur de l'instance les valide en attendant. Réessayez ; si cela dure, un opérateur doit rétablir le stockage »
    Et api-stock reste sans propriétaire
    Quand Nadia la valide
    Alors paiements lit « Validée par Nadia »

    Exemples:
      | abîmé                                                   |
      | le journal de l'option est abîmé                        |
      | la dernière ligne du journal de l'option est coupée     |
