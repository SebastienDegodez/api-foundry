using Foundry.Application.Access;
using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.UnitTest.Authorization;

namespace Foundry.UnitTest.RepeatableCalls;

/// <summary>A person of a partner company creates nothing: their key is neither read nor kept.</summary>
public sealed class RepeatableCallRightsTest
{
    private static readonly RepeatableCallId Id = new(new string('a', 64));
    private static readonly CallPrint Print = new("print");
    private static readonly PartnerUser Partner = PartnerUser.Of("lumen-bank");

    [Fact]
    public async Task A_partner_is_refused_before_any_key_is_read_or_kept()
    {
        await Assert.ThrowsAsync<NotAnInternalUserException>(() => new ReadFirstAnswerUseCase(null!, Partner).HandleAsync(new ReadFirstAnswerQuery(Id, Print), Stop));
        await Assert.ThrowsAsync<NotAnInternalUserException>(() => new StartRepeatableCallUseCase(null!, TimeProvider.System, Partner).HandleAsync(new StartRepeatableCallCommand(Id, Print), Stop));
        await Assert.ThrowsAsync<NotAnInternalUserException>(() => new EndRepeatableCallUseCase(null!, TimeProvider.System, Partner).HandleAsync(new EndRepeatableCallCommand(Id, Print, null), Stop));
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;
}
