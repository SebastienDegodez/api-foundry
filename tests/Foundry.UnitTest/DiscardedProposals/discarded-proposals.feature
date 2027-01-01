# language: fr
@discarded-proposals
Fonctionnalité: Retirer une proposition tant que rien n'en est parti
  Une proposition, demandée par une personne ou par l'agent à qui elle l'a confiée, se retire tant qu'aucune pull request
  n'en est ouverte. Après, c'est la pull request qui se ferme. Retirer deux fois donne la même réponse.

  Contexte:
    Étant donné une proposition de payments-team pour cart-api

  @AC-01
  Scénario: Claire retire une proposition créée par erreur
    Quand Claire, Contributrice de payments-team, retire la proposition
    Alors payments-team n'a plus de proposition
    Et le journal dit pour ses 2 exemples que Claire l'a retirée

  @AC-01
  Scénario: Une proposition partie en pull request ne se retire plus
    Étant donné la pull request 7 ouverte depuis la proposition
    Quand Claire, Contributrice de payments-team, retire la proposition
    Alors le retrait est refusé : la pull request 7 en est ouverte
    Et payments-team garde sa proposition

  @AC-01
  Scénario: Une proposition approuvée dont rien n'est parti se retire encore
    Étant donné la proposition approuvée
    Quand Claire, Contributrice de payments-team, retire la proposition
    Alors payments-team n'a plus de proposition

  @AC-01
  Scénario: Une proposition dont tous les exemples sont rejetés, pas encore approuvée, se retire
    Étant donné tous ses exemples rejetés
    Quand Claire, Contributrice de payments-team, retire la proposition
    Alors payments-team n'a plus de proposition

  @AC-01
  Scénario: Approuvée sans aucun exemple gardé, rien ne dit si sa pull request est ouverte
    Étant donné la proposition approuvée, tous ses exemples rejetés
    Quand Claire, Contributrice de payments-team, retire la proposition
    Alors le retrait est refusé : la proposition est approuvée
    Et payments-team garde sa proposition

  @AC-01
  Scénario: La proposition d'une API sans équipe propriétaire se retire
    Étant donné que plus aucune équipe ne possède cart-api
    Quand Claire, Contributrice de payments-team, retire la proposition
    Alors payments-team n'a plus de proposition

  @AC-01
  Scénario: La pull request d'une autre proposition n'empêche rien
    Étant donné la pull request 8 ouverte depuis une autre proposition
    Quand Claire, Contributrice de payments-team, retire la proposition
    Alors payments-team n'a plus de proposition

  @AC-03
  Scénario: Retirer deux fois ne change rien de plus
    Quand Claire, Contributrice de payments-team, retire la proposition
    Et Claire, Contributrice de payments-team, retire la proposition
    Alors aucun retrait n'est refusé
    Et le journal dit pour ses 2 exemples que Claire l'a retirée

  @AC-03
  Scénario: Une proposition que personne n'a demandée ne se retire pas
    Étant donné une autre proposition déjà retirée de payments-team
    Quand Claire, Contributrice de payments-team, retire une proposition inconnue
    Alors le retrait est refusé : payments-team n'a pas cette proposition

  @AC-03
  Scénario: Une proposition décidée puis oubliée à son échéance n'a pas été retirée
    Étant donné la proposition approuvée, puis oubliée à son échéance
    Quand Claire, Contributrice de payments-team, retire la proposition
    Alors le retrait est refusé : payments-team n'a pas cette proposition

  @rights
  Scénario: Qui n'est pas de l'espace n'apprend pas qu'une proposition y a été retirée
    Étant donné la proposition déjà retirée
    Quand Léa, Contributrice de checkout-team, retire la proposition
    Alors le retrait est refusé : payments-team n'est pas son espace

  @rights
  Plan du Scénario: Seul qui peut modifier l'API retire la proposition
    Quand <personne>, retire la proposition
    Alors le retrait est refusé : <raison>
    Et payments-team garde sa proposition

    Exemples:
      | personne                               | raison                                          |
      | Karim, Lecteur de payments-team        | il manque « API : Modifier » dans payments-team |
      | Léa, Contributrice de checkout-team    | payments-team n'est pas son espace              |
      | l'assistant de Claire, Agent de payments-team | une personne doit le faire               |
