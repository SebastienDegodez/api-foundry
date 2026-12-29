# language: fr
@my-agents
Fonctionnalité: La personne garde la main sur ses agents
  Un agent connecté garde ses droits jusqu'à ce que sa personne les change ou le déconnecte. Un changement compte dès l'appel suivant.
  Karim est contributeur de payments-team, lecteur de loyalty. Nadia administre l'instance.

  Contexte:
    Étant donné l'agent « claude-code » de Karim, connecté pour proposer dans « payments-team »

  # AC-01
  Scénario: Karim voit ses agents, leurs droits et leur dernière activité
    Étant donné l'agent « assistant » de Karim, connecté pour lire « loyalty »
    Et l'agent « recette » d'Omar, connecté pour lire « payments-team »
    Quand l'agent « claude-code » de Karim a servi à « 10:15 »
    Alors Karim voit ses agents
      | agent       | espace        | propose | dernière activité |
      | assistant   | loyalty       | non     | aucune            |
      | claude-code | payments-team | oui     | 10:15             |

  Scénario: La dernière activité n'est écrite qu'une fois par heure
    Quand l'agent « claude-code » de Karim a servi à « 10:15 »
    Et l'agent « claude-code » de Karim a servi à « 10:40 »
    Alors sa dernière activité est « 10:15 »
    Quand l'agent « claude-code » de Karim a servi à « 11:15 »
    Alors sa dernière activité est « 11:15 »

  Scénario: Une dernière activité illisible est dite inconnue
    Étant donné l'agent « claude-code » de Karim a servi à « 10:15 »
    Et personne ne peut lire la dernière activité gardée
    Et l'agent « assistant » de Karim, connecté pour lire « loyalty »
    Alors Karim voit ses agents
      | agent       | espace        | propose | dernière activité |
      | assistant   | loyalty       | non     | aucune            |
      | claude-code | payments-team | oui     | inconnue          |

  Scénario: Un agent qui attend ou qui est refusé n'est pas un agent connecté
    Étant donné l'agent « assistant » de Karim qui attend
    Alors Karim ne voit que l'agent « claude-code »

  # AC-02
  Scénario: Retirer le droit de proposer
    Quand Karim retire à l'agent « claude-code » le droit de proposer
    Alors l'agent « claude-code » de Karim lit « payments-team » et n'y propose plus
    Et le journal garde que « Karim » l'a décidé

  Scénario: Donner de nouveau le droit de proposer
    Étant donné Karim retire à l'agent « claude-code » le droit de proposer
    Quand Karim donne à l'agent « claude-code » le droit de proposer
    Alors l'agent « claude-code » de Karim propose dans « payments-team »

  Scénario: Un droit déjà donné n'est pas décidé deux fois
    Quand Karim donne à l'agent « claude-code » le droit de proposer
    Alors le journal ne garde rien de plus

  Scénario: Un lecteur ne donne pas le droit de proposer
    Étant donné l'agent « assistant » de Karim, connecté pour lire « loyalty »
    Quand Karim donne à l'agent « assistant » le droit de proposer
    Alors c'est refusé avec « ReaderMayNotChange »

  Scénario: Karim a quitté l'espace : il retire, il ne donne plus
    Étant donné Karim quitte payments-team
    Quand Karim donne à l'agent « claude-code » le droit de proposer
    Alors c'est refusé avec « NotATeamSpaceMember »
    Quand Karim retire à l'agent « claude-code » le droit de proposer
    Alors Karim voit ses agents
      | agent       | espace        | propose | dernière activité |
      | claude-code | payments-team | non     | aucune            |

  # AC-03
  Plan du scénario: Déconnecter
    Quand <qui> déconnecte l'agent « claude-code » de Karim
    Alors l'agent « claude-code » de Karim n'est plus connecté
    Et Karim ne voit aucun agent
    Et le journal garde que « <qui> » l'a décidé

    Exemples:
      | qui   |
      | Karim |
      | Nadia |

  Scénario: Un agent déconnecté peut demander de nouveau
    Étant donné Karim déconnecte l'agent « claude-code » de Karim
    Quand l'agent « claude-code » de Karim se présente
    Alors il attend Karim, sans aucun droit

  Scénario: Déconnecter deux fois
    Étant donné Karim déconnecte l'agent « claude-code » de Karim
    Quand Karim déconnecte l'agent « claude-code » de Karim
    Alors c'est refusé avec « AgentNotFound »
    Quand Nadia déconnecte l'agent « claude-code » de Karim
    Alors c'est refusé avec « AgentNotFound »
    Quand Karim donne à l'agent « claude-code » le droit de proposer
    Alors c'est refusé avec « AgentNotFound »

  Scénario: L'agent de quelqu'un d'autre
    Quand Omar déconnecte l'agent « claude-code » de Karim
    Alors c'est refusé avec « AgentNotFound »
    Quand Omar retire le droit de proposer à l'agent « claude-code » de Karim
    Alors c'est refusé avec « AgentNotFound »
    Et l'agent « claude-code » de Karim propose dans « payments-team »

  Scénario: Une administratrice voit tous les agents, mais n'en change pas les droits
    Étant donné l'agent « recette » d'Omar, connecté pour lire « payments-team »
    Alors Nadia voit les agents « recette d'Omar, claude-code de Karim »
    Et Karim ne voit pas la liste de l'instance
    Quand Nadia retire le droit de proposer à l'agent « claude-code » de Karim
    Alors c'est refusé avec « AgentNotFound »

  Scénario: La liste de l'instance se lit depuis la page web
    Quand Nadia ouvre la liste de l'instance sans la page web
    Alors c'est refusé avec « WebSignInRequired »

  # AC-04
  Plan du scénario: Un agent ne change ni ses droits ni ceux d'un autre
    Étant donné l'agent « assistant » de Karim, connecté pour lire « loyalty »
    Quand l'agent « claude-code » de Karim <change> l'agent « <autre> »
    Alors c'est refusé avec « WebSignInRequired »

    Exemples:
      | change            | autre       |
      | fait proposer     | claude-code |
      | fait proposer     | assistant   |
      | déconnecte        | assistant   |
