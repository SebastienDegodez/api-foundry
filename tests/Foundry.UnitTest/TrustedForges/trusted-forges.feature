# language: fr
@trusted-forges
Fonctionnalité: Déclarer l'organisation Azure DevOps dont les pipelines peuvent lire un contrat
  L'administrateur de l'instance déclare une organisation Azure DevOps par son identifiant. Foundry vérifie que l'émetteur des jetons de
  ses pipelines existe, puis lui fait confiance, à lui seul. Aucune adresse n'est saisie : elle se déduit de l'identifiant.
  Thomas et Nadia administrent l'instance ; contoso a l'identifiant 7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913.

  # AC-01
  Scénario: Une organisation déclarée montre son émetteur
    Quand Thomas déclare contoso avec l'identifiant 7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913 le 2026-12-26
    Alors il lit « Azure DevOps · contoso · https://vstoken.dev.azure.com/7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913 · déclarée par Thomas »
    Et le journal affiche « Thomas · 2026-12-26 · contoso déclarée »

  # AC-02
  Plan du scénario: Seul un administrateur de l'instance connecté à la page web déclare une organisation
    Quand <qui> tente de déclarer contoso
    Alors c'est refusé : <refus>
    Et contoso ne figure pas dans la liste
    Et aucun émetteur n'a été interrogé

    Exemples:
      | qui                                     | refus                      |
      | Inès, qui gère acme-payments            | administrateur requis      |
      | un partenaire du groupe des administrateurs | administrateur requis  |
      | Thomas, avec un jeton personnel         | administrateur requis      |
      | un agent de Thomas                      | connexion à la page requise |
      | Thomas, hors de la page web             | connexion à la page requise |

  Plan du scénario: Seul un administrateur de l'instance connecté à la page web retire une organisation
    Étant donné contoso déclarée
    Quand <qui> tente de retirer contoso
    Alors c'est refusé : <refus>
    Et contoso figure dans la liste

    Exemples:
      | qui                          | refus                       |
      | Inès, qui gère acme-payments | administrateur requis       |
      | Thomas, hors de la page web  | connexion à la page requise |

  Plan du scénario: Seul un administrateur de l'instance connecté à la page web lit la liste
    Étant donné contoso déclarée
    Quand <qui> tente de lire la liste
    Alors c'est refusé : <refus>

    Exemples:
      | qui                          | refus                       |
      | Inès, qui gère acme-payments | administrateur requis       |
      | Thomas, hors de la page web  | connexion à la page requise |

  # AC-03
  Plan du scénario: Un identifiant dont l'émetteur ne se confirme pas n'est pas enregistré
    Étant donné que l'émetteur de 7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b914 <émetteur>
    Quand Thomas tente de déclarer contoso avec l'identifiant 7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b914
    Alors c'est refusé : <refus>
    Et rien n'est enregistré

    Exemples:
      | émetteur                         | refus                      |
      | n'existe pas                     | organisation introuvable   |
      | ne répond pas                    | émetteur injoignable       |
      | est celui d'une autre organisation | autre émetteur           |

  # AC-04
  Scénario: Une organisation retirée sort de la liste
    Étant donné contoso déclarée
    Quand Thomas la retire le 2027-01-15
    Alors contoso ne figure pas dans la liste
    Et le journal affiche « Thomas · 2027-01-15 · contoso retirée »

  Scénario: Une organisation retirée se déclare de nouveau, et son émetteur est vérifié de nouveau
    Étant donné contoso déclarée
    Quand Thomas la retire le 2027-01-15
    Et Nadia déclare contoso avec l'identifiant 7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913 le 2027-02-01
    Alors il lit « Azure DevOps · contoso · https://vstoken.dev.azure.com/7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913 · déclarée par Nadia »
    Et l'émetteur a été interrogé 2 fois

  Scénario: Une organisation qui n'est pas déclarée ne se retire pas
    Quand Thomas tente de retirer contoso
    Alors c'est refusé : organisation non déclarée
    Et rien n'est enregistré

  Plan du scénario: Une organisation ne se déclare pas deux fois
    Étant donné contoso déclarée
    Quand Thomas tente de déclarer <nom> avec l'identifiant <identifiant>
    Alors c'est refusé : <refus>
    Et l'émetteur a été interrogé 1 fois
    Et la liste ne montre que contoso

    Exemples:
      | nom     | identifiant                          | refus                                                                |
      | contoso | 7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913 | déjà déclarée sous le nom contoso                                    |
      | autre   | 7F3C1A52-0B8E-4D7A-9C55-2E61D0A4B913 | déjà déclarée sous le nom contoso                                    |
      | Contoso | 11111111-0b8e-4d7a-9c55-2e61d0a4b913 | nom déjà pris par 7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913              |

  Scénario: De deux administrateurs qui déclarent la même organisation à la fois, un seul est enregistré
    Étant donné que Nadia déclare contoso pendant que Foundry interroge l'émetteur pour Thomas
    Quand Thomas tente de déclarer contoso
    Alors c'est refusé : déjà déclarée sous le nom contoso
    Et il lit « Azure DevOps · contoso · https://vstoken.dev.azure.com/7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913 · déclarée par Nadia »

  Scénario: Une décision porte l'heure où elle est enregistrée, pas celle où elle est demandée
    Étant donné que l'émetteur met 8 secondes à répondre
    Quand Thomas déclare contoso avec l'identifiant 7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913 le 2026-12-26
    Alors il lit « Azure DevOps · contoso · https://vstoken.dev.azure.com/7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913 · déclarée par Thomas »

  Scénario: Les organisations se lisent par nom, et le journal du plus récent au plus ancien
    Quand Thomas déclare fabrikam avec l'identifiant 11111111-0b8e-4d7a-9c55-2e61d0a4b913 le 2026-12-26
    Et Thomas déclare Contoso avec l'identifiant 7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913 le 2026-12-27
    Et Thomas déclare adatum avec l'identifiant 22222222-0b8e-4d7a-9c55-2e61d0a4b913 le 2026-12-28
    Alors la liste montre dans l'ordre « adatum, Contoso, fabrikam »
    Et le journal montre dans l'ordre « adatum, Contoso, fabrikam »

  Plan du scénario: Ce qui est saisi doit se lire
    Quand Thomas tente de déclarer « <nom> » avec l'identifiant « <identifiant> »
    Alors c'est refusé : <refus>
    Et aucun émetteur n'a été interrogé

    Exemples:
      | nom     | identifiant                                                  | refus                |
      | contoso |                                                              | identifiant illisible |
      | contoso | contoso                                                      | identifiant illisible |
      | contoso | 00000000-0000-0000-0000-000000000000                         | identifiant illisible |
      | contoso | 7f3c1a520b8e4d7a9c552e61d0a4b913                             | identifiant illisible |
      | contoso | https://evil.example/7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913    | identifiant illisible |
      | contoso | 7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913/../evil                 | identifiant illisible |
      | contoso | 7f3c1a52-0x8e-4d7a-9c55-2e61d0a4b913                         | identifiant illisible |
      | contoso | 7f3c1a52-+b8e-4d7a-9c55-2e61d0a4b913                         | identifiant illisible |

  Plan du scénario: Le nom suit la règle d'Azure DevOps, si bien que deux organisations ne se confondent jamais
    Quand Thomas tente de déclarer « <nom> » avec l'identifiant « 7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913 »
    Alors c'est refusé : nom illisible
    Et aucun émetteur n'a été interrogé

    Exemples: vide, un tiret au bord, une espace, une lettre accentuée, un « с » cyrillique, une adresse, 50 caractères
      | nom                                                |
      |                                                    |
      | ---                                                |
      | -contoso                                           |
      | contoso-                                           |
      | contoso corp                                       |
      | contosé                                            |
      | сontoso                                            |
      | contoso · https://evil.example                     |
      | a123456789b123456789c123456789d123456789e123456789 |

  Plan du scénario: Un nom qu'Azure DevOps admet se déclare
    Quand Thomas déclare <nom> avec l'identifiant 7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913 le 2026-12-26
    Alors la liste montre dans l'ordre « <nom> »

    Exemples: d'un caractère à 49
      | nom                                               |
      | 7                                                 |
      | Contoso--France-2                                 |
      | a123456789b123456789c123456789d123456789e12345678 |

  Scénario: Les espaces autour de ce qui est saisi ne comptent pas
    Quand Thomas déclare « contoso » avec l'identifiant, des espaces autour des deux
    Alors il lit « Azure DevOps · contoso · https://vstoken.dev.azure.com/7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913 · déclarée par Thomas »

  Scénario: Un journal illisible ne fait confiance à personne
    Étant donné contoso déclarée
    Et que le journal ne se lit plus
    Quand Thomas tente de lire la liste
    Alors c'est refusé : journal illisible
    Quand Thomas tente de déclarer contoso
    Alors c'est refusé : journal illisible
    Et l'émetteur a été interrogé 1 fois
