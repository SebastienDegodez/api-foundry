# language: fr
@apis-without-owner
Fonctionnalité: Une API sans propriétaire se voit par quatre faits seulement
  Aucune équipe ne répond d'une API sans propriétaire : l'entreprise lit son nom, son protocole, sa version et sa date
  d'import, rien d'autre, et personne ne la modifie tant qu'un administrateur ne l'a pas affectée. La recherche ne la
  trouve que par son nom. Une fois affectée, toute l'entreprise lit son détail et son équipe la modifie.

  Contexte:
    Étant donné les espaces paiements et checkout
    Et acme/checkout-api, rattaché à checkout par les réglages de l'instance

  Scénario: AC-01 Sa carte ne porte que quatre faits
    Étant donné api-stock 1.4.0, REST, importée le 2026-12-10 sans dépôt rattaché, avec 6 opérations, un audit, des écarts et des exemples
    Quand Karim, membre de checkout, ouvre le catalogue
    Alors la carte d'api-stock porte « api-stock · REST · 1.4.0 · importée le 2026-12-10 · Sans propriétaire »
    Et elle ne porte ni description, ni audit, ni écart, ni nombre d'exemples
    Et le panneau des changements et le bloc de fiabilité ne comptent rien d'api-stock

  Scénario: AC-02 Sa page ne montre rien de plus
    Étant donné api-stock 1.4.0, REST, importée le 2026-12-10 sans dépôt rattaché, avec 6 opérations, un audit, des écarts et des exemples
    Quand Karim, membre de checkout, ouvre la page d'api-stock
    Alors la page donne « api-stock · REST · 1.4.0 · importée le 2026-12-10 · Sans propriétaire »
    Et elle ne donne ni opération, ni trafic, ni exemple, ni audit, ni écart, ni adresse de mock
    Et la page de l'opération stock.reserve d'api-stock est refusée : « api-stock n'a pas de propriétaire »

  Plan du Scénario: AC-02 L'administratrice de l'instance et un membre d'une autre équipe lisent la même page
    Étant donné api-stock 1.4.0, REST, importée le 2026-12-10 sans dépôt rattaché, avec 6 opérations, un audit, des écarts et des exemples
    Quand <personne> ouvre la page d'api-stock
    Alors la page donne « api-stock · REST · 1.4.0 · importée le 2026-12-10 · Sans propriétaire »
    Et elle ne donne ni opération, ni trafic, ni exemple, ni audit, ni écart, ni adresse de mock

    Exemples:
      | personne                    |
      | Nadia, qui administre l'instance |
      | Claire, membre de paiements |

  Scénario: AC-03 Personne ne propose ses exemples
    Étant donné api-stock 1.4.0, REST, importée le 2026-12-10 sans dépôt rattaché
    Quand Karim, membre de checkout, propose des exemples d'api-stock
    Alors il lit « api-stock n'a pas de propriétaire »
    Et aucune proposition n'est créée dans checkout

  Scénario: AC-04 Une fois affectée, toute l'entreprise la lit et son équipe la modifie
    Étant donné api-stock 1.4.0, REST, importée le 2026-12-10 sans dépôt rattaché, avec 6 opérations, un audit, des écarts et des exemples
    Quand Nadia affecte api-stock à checkout
    Alors Claire, membre de paiements seulement, voit les 6 opérations d'api-stock
    Et Claire, membre de paiements, trouve api-stock en cherchant « stock.reserve »
    Et Karim, membre de checkout, peut modifier api-stock
    Et Claire, membre de paiements, ne peut pas modifier api-stock car elle appartient à checkout

  Scénario: AC-05 La recherche ne la trouve que par son nom
    Étant donné api-stock 1.4.0, REST, importée le 2026-12-10 sans dépôt rattaché, avec 6 opérations, un audit, des écarts et des exemples
    Alors Karim, membre de checkout, ne trouve rien en cherchant « stock.reserve »
    Et Karim, membre de checkout, ne trouve rien en cherchant « quantity »
    Et Karim, membre de checkout, trouve la carte d'api-stock en cherchant « api-stock »

  Scénario: Une nouvelle version importée sans dépôt rattaché reste sans propriétaire
    Étant donné api-stock 1.4.0, REST, importée le 2026-12-10 sans dépôt rattaché
    Et api-stock 1.5.0, REST, importée le 2026-12-20 sans dépôt rattaché
    Quand Karim, membre de checkout, ouvre le catalogue
    Alors la carte d'api-stock porte « api-stock · REST · 1.5.0 · importée le 2026-12-20 · Sans propriétaire »

  Scénario: Le dépôt rattaché d'une API lui donne son équipe
    Étant donné api-stock 1.4.0, REST, importée le 2026-12-10 de acme/checkout-api, avec 6 opérations, un audit, des écarts et des exemples
    Quand Karim, membre de checkout, ouvre la page d'api-stock
    Alors la page montre les 6 opérations d'api-stock, de checkout

  Scénario: Le texte pour un agent ne dit que les quatre faits
    Étant donné api-stock 1.4.0, REST, importée le 2026-12-10 sans dépôt rattaché, avec 6 opérations, un audit, des écarts et des exemples
    Quand Karim, membre de checkout, lit le Markdown d'api-stock et l'index du catalogue
    Alors l'index porte « Sans propriétaire · version 1.4.0 · REST · importée le 2026-12-10 »
    Et le Markdown porte ces quatre faits, et ni opération, ni audit, ni adresse de mock

  Scénario: Une API privée devenue sans propriétaire reste cachée des équipes
    Étant donné api-stock 1.4.0, REST, importée le 2026-12-10 sans dépôt rattaché
    Et api-stock est privée
    Quand Karim, membre de checkout, ouvre le catalogue
    Alors le catalogue ne montre pas api-stock
    Et la page d'api-stock répond à Karim, membre de checkout, comme pour une API inconnue

  Plan du Scénario: Un journal illisible ne dit plus qu'elle n'a pas de propriétaire, mais personne ne la modifie
    Étant donné api-stock 1.4.0, REST, importée le 2026-12-10 sans dépôt rattaché, avec 6 opérations, un audit, des écarts et des exemples
    Et une ligne du journal <journal> que rien ne permet de lire
    Quand Karim, membre de checkout, ouvre la page d'api-stock
    Alors la page montre les 6 opérations d'api-stock, de propriétaire inconnu
    Et Karim, membre de checkout, ne propose rien pour api-stock, ni par son nom, ni avec son contrat, car <raison>

    Exemples:
      | journal          | raison                     |
      | des affectations | ApiAssignmentsUnreadable   |
      | des dépôts       | TeamRepositoriesUnreadable |
