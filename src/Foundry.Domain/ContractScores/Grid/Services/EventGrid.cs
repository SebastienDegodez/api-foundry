using Foundry.Domain.ContractScores.Contract;

namespace Foundry.Domain.ContractScores.Grid;

/// <summary>
/// The criteria of an API that sends or receives events (AsyncAPI), what each is worth for the agents and for the humans, and
/// the limits of its status. It has neither the errors nor the pages of an API one calls, so it has a grid of its own.
/// </summary>
internal static class EventGrid
{
    private static readonly Criterion<EventContract> ThirdVersion = Understand("asyncapi-3", contract => contract.Exchange.Brokers.Give(EventExtra.ThirdVersion));
    private static readonly Criterion<EventContract> DescribedChannels = Understand("described-channels", contract => contract.Exchange.Routes.DescribedChannels());
    private static readonly Criterion<EventContract> ExplainedMessages = Understand("explained-messages", contract => contract.Messages.Tell(MessageTrait.Explained));
    private static readonly Criterion<EventContract> DefinedContents = Understand("defined-contents", contract => contract.Messages.Tell(MessageTrait.Content));
    private static readonly Criterion<EventContract> DescribedEventFields = Understand("described-event-fields", contract => contract.Messages.Fields.Described());
    private static readonly Criterion<EventContract> ConformingMessages = Understand("conforming-messages", contract => contract.Messages.Tell(MessageTrait.Example));

    private static readonly Criterion<EventContract> ExplainedExchanges = new(new("explained-exchanges", CriterionFamily.Call), contract => contract.Exchange.Routes.ExplainedOperations());
    private static readonly Criterion<EventContract> CompleteBroker = new(new("complete-broker", CriterionFamily.Call), contract => contract.Exchange.Brokers.Reachable());
    private static readonly Criterion<EventContract> ContentFormat = new(new("content-format", CriterionFamily.Call), contract => contract.Messages.Tell(MessageTrait.Format));
    private static readonly Criterion<EventContract> ProtocolSettings = new(new("protocol-settings", CriterionFamily.Call), contract => contract.Exchange.Brokers.Give(EventExtra.Settings));

    private static readonly Criterion<EventContract> FollowedMessages = new(new("followed-messages", CriterionFamily.Recover), contract => contract.Messages.Tell(MessageTrait.Correlation));
    private static readonly Criterion<EventContract> RecognisedDuplicates = new(new("recognised-duplicates", CriterionFamily.Recover), contract => contract.Messages.Tell(MessageTrait.Identifier));

    private static readonly Criterion<EventContract> BrokerAccess = new(new("broker-access", CriterionFamily.Secure), contract => contract.Exchange.Brokers.TellTheirAccess());
    private static readonly Criterion<EventContract> EncryptedBroker = new(new("encrypted-broker", CriterionFamily.Secure), contract => contract.Exchange.Brokers.Protected());

    private static readonly Criterion<EventContract> EventContact = new(new("event-contact", CriterionFamily.Follow), contract => contract.Exchange.Brokers.Give(EventExtra.Contact));
    private static readonly Criterion<EventContract> EventLicence = new(new("event-licence", CriterionFamily.Follow), contract => contract.Exchange.Brokers.Give(EventExtra.Licence));

    private static readonly GridLimit ClearBroker = UnlessWhole(EncryptedBroker, ReadinessLevel.Basic);

    private static readonly AudienceGrid Agents = new(
    [
        new(ThirdVersion.Name, 5),
        new(DescribedChannels.Name, 5),
        new(ExplainedMessages.Name, 10),
        new(DefinedContents.Name, 10),
        new(DescribedEventFields.Name, 15),
        new(ConformingMessages.Name, 5),
        new(ExplainedExchanges.Name, 10),
        new(CompleteBroker.Name, 5),
        new(ContentFormat.Name, 5),
        new(ProtocolSettings.Name, 2),
        new(FollowedMessages.Name, 5),
        new(RecognisedDuplicates.Name, 5),
        new(BrokerAccess.Name, 10),
        new(EncryptedBroker.Name, 5),
    ],
    [GridLimit.BrokenReference, ClearBroker, UnlessWhole(DefinedContents, ReadinessLevel.Ready)]);

    private static readonly AudienceGrid Humans = new(
    [
        new(ThirdVersion.Name, 5),
        new(DescribedChannels.Name, 10),
        new(ExplainedMessages.Name, 10),
        new(DefinedContents.Name, 10),
        new(DescribedEventFields.Name, 10),
        new(ConformingMessages.Name, 10),
        new(ExplainedExchanges.Name, 5),
        new(CompleteBroker.Name, 5),
        new(BrokerAccess.Name, 10),
        new(EventContact.Name, 2),
        new(EventLicence.Name, 2),
    ],
    [GridLimit.BrokenReference, ClearBroker]);

    internal static readonly Grid<EventContract> Grid = new(
    [
        ThirdVersion, DescribedChannels, ExplainedMessages, DefinedContents, DescribedEventFields, ConformingMessages,
        ExplainedExchanges, CompleteBroker, ContentFormat, ProtocolSettings,
        FollowedMessages, RecognisedDuplicates,
        BrokerAccess, EncryptedBroker,
        EventContact, EventLicence,
    ],
    new(Agents, Humans));

    private static Criterion<EventContract> Understand(string code, Func<EventContract, Judgement> judge) => new(new(code, CriterionFamily.Understand), judge);

    /// <summary>The status goes no further than this level when a subject of the contract does not meet the criterion.</summary>
    private static GridLimit UnlessWhole(Criterion<EventContract> criterion, ReadinessLevel level) =>
        new(new(criterion.Name.Code, level), contract => !contract.On(criterion.Name).Share.IsWhole());
}
