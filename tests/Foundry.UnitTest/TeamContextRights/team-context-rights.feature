# language: fr
@team-context-rights
Fonctionnalité: Le contexte d'équipe se modifie, les réglages de l'espace se gèrent
  Le contexte d'équipe (dictionnaires, mémoire, seuil de confiance, premier lancement) se change avec le droit
  « API : Modifier », que le Contributeur a. Les réglages de l'espace (langue des PR, rétention du trafic) valent pour
  tous : ils demandent « Contexte d'équipe : Gérer », que seul l'Administrateur d'espace a. Chaque cas d'usage le
  vérifie lui-même, sans compter sur l'API.

  Contexte:
    Étant donné le contexte d'équipe de payments-team, avec un dictionnaire, une valeur apprise et des réglages

  @AC-02
  Scénario: Lucas, Contributeur, ouvre la PR d'un dictionnaire, pas celle des réglages
    Quand Lucas, Contributeur de payments-team, ouvre la PR d'un dictionnaire
    Et Lucas, Contributeur de payments-team, ouvre la PR des réglages de l'espace
    Alors la première est ouverte et la seconde est refusée : il manque « Contexte d'équipe : Gérer » dans payments-team

  @AC-02
  Plan du Scénario: Le Contributeur change le contexte d'équipe, le Lecteur non
    Quand Lucas, Contributeur de payments-team, <change>
    Alors le changement est fait
    Quand Karim, Lecteur de payments-team, <change>
    Alors le changement est refusé : il manque « API : Modifier » dans payments-team

    Exemples:
      | change                                      |
      | prévisualise la PR d'un dictionnaire        |
      | essaie la PR d'un dictionnaire              |
      | ouvre la PR d'un dictionnaire               |
      | ouvre la PR du seuil de confiance           |
      | ouvre la PR d'une valeur apprise            |
      | écarte une valeur apprise                   |
      | écarte une valeur du trafic                 |
      | fait le premier lancement                   |

  @AC-02
  Plan du Scénario: Seul l'Administrateur d'espace change les réglages
    Quand Inès, Administratrice d'espace de payments-team, <change>
    Alors le changement est fait
    Quand Lucas, Contributeur de payments-team, <change>
    Alors le changement est refusé : il manque « Contexte d'équipe : Gérer » dans payments-team
    Quand Inès, Administratrice d'espace de checkout-team, <change>
    Alors le changement est refusé : payments-team n'est pas son espace
    Quand Karim, Lecteur de payments-team, <change>
    Alors le changement est refusé : il manque « API : Modifier » dans payments-team

    Exemples:
      | change                                      |
      | prévisualise la PR des réglages de l'espace |
      | essaie la PR des réglages de l'espace       |
      | ouvre la PR des réglages de l'espace        |

  @AC-02
  Scénario: Refaire le premier lancement change des réglages déjà faits
    Quand Lucas, Contributeur de payments-team, fait le premier lancement
    Alors le changement est fait
    Quand Lucas, Contributeur de payments-team, fait le premier lancement
    Alors le changement est refusé : il manque « Contexte d'équipe : Gérer » dans payments-team
    Quand Inès, Administratrice d'espace de payments-team, fait le premier lancement
    Alors le changement est fait

  @AC-02
  Scénario: Le premier lancement fait dit à chacun s'il peut le refaire
    Quand Lucas, Contributeur de payments-team, fait le premier lancement
    Alors Lucas, Contributeur de payments-team, lit le premier lancement sans pouvoir le refaire
    Et Inès, Administratrice d'espace de payments-team, lit le premier lancement et peut le refaire

  @AC-02
  Scénario: Administrer l'instance ne donne pas les réglages d'un espace
    Quand Nadia, Administratrice de l'instance et Contributrice de payments-team, ouvre la PR des réglages de l'espace
    Alors le changement est refusé : il manque « Contexte d'équipe : Gérer » dans payments-team

  @AC-02
  Scénario: Chaque membre lit les réglages et sait s'il peut les changer
    Alors Inès, Administratrice d'espace de payments-team, lit les réglages et peut les changer
    Et Lucas, Contributeur de payments-team, lit les réglages sans pouvoir les changer
    Et Karim, Lecteur de payments-team, lit les réglages sans pouvoir les changer
    Et Léa, Contributrice de checkout-team, ne lit pas les réglages
