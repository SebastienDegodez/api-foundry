using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>Port of <see cref="CallOperationUseCase"/>: the body of a call, written as the mock reads it (JSON, FR-501).</summary>
public interface ICallBodies
{
    /// <summary>
    /// The text of this body, empty when the call has none; refused with <see cref="CallArgumentRefusedException"/> when a
    /// field typed whole (an array of objects) is no JSON.
    /// </summary>
    string Written(CallValue? body);
}
