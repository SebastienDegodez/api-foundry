using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>Port of <see cref="CallOperationUseCase"/> and <see cref="CallRecetteOperationUseCase"/>: the bodies of a call, the one sent and the one answered (JSON, FR-501, FR-503).</summary>
public interface ICallBodies
{
    /// <summary>
    /// The text of this body, empty when the call has none; refused with <see cref="CallArgumentRefusedException"/> when a
    /// field typed whole (an array of objects) is no JSON.
    /// </summary>
    string Written(CallValue? body);

    /// <summary>The code and the message this body of a declared error gives, each none when it gives none or is no JSON.</summary>
    CallErrorViewModel ErrorOf(string body);

    /// <summary>
    /// Every text this body can be shown as, beside itself: the names and the texts of its members, their escapes read, and the
    /// path of each member (<c>owner.name</c>); none when it is no JSON.
    /// </summary>
    IReadOnlyList<string> TextsOf(string body);
}
