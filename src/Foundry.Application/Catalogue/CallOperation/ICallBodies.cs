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
    /// This body where <see cref="RecetteSecret.Mark"/> stands for each value, and for each name of a member, that repeats a part
    /// of the secret once its escapes are read, a name with the path it is shown under (<c>owner.name</c>); the body itself when
    /// none does. None when it is no JSON, or when one of its texts cannot be decoded: nothing is said of the others then.
    /// </summary>
    string? Without(RecetteSecret secret, string body);
}
