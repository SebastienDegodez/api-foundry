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

  @AC-01
  Scénario: Une proposition partie en pull request ne se retire plus
    Étant donné la pull request 7 ouverte depuis la proposition
    Quand Claire, Contributrice de payments-team, retire la proposition
    Alors le retrait est refusé : la pull request 7 en est ouverte
    Et payments-team garde sa proposition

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
