using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>Port of <see cref="CallOperationUseCase"/>: the bodies of a call, the one sent and the one answered (JSON, FR-501, FR-503).</summary>
public interface ICallBodies
{
    /// <summary>
    /// The text of this body, empty when the call has none; refused with <see cref="CallArgumentRefusedException"/> when a
    /// field typed whole (an array of objects) is no JSON.
    /// </summary>
    string Written(CallValue? body);

    /// <summary>The code and the message this body of a declared error gives, each none when it gives none or is no JSON.</summary>
    CallErrorViewModel ErrorOf(string body);
}
