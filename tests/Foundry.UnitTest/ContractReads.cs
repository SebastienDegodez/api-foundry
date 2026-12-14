using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;

namespace Foundry.UnitTest;

/// <summary>
/// Reads a contract through the asynchronous port for the tests that bound the read by time or refuse it inside a lambda: the
/// in-memory reader completes synchronously, so nothing blocks.
/// </summary>
internal static class ContractReads
{
    internal static RestContract Read(this IContractReaderGateway reader, ContractDocument document) =>
        reader.ReadAsync(document, TestContext.Current.CancellationToken).AsTask().GetAwaiter().GetResult();
}
