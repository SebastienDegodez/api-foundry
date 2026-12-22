using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// What a status is for the contract of an operation (FR-503): declared by its code, by its range or by <c>default</c>, a
/// success under 400. The scenarios of operation-answer.feature tell the story; these cases are the forms of a status the
/// reference contracts do not write.
/// </summary>
public sealed class DeclaredStatusesTests
{
    [Theory]
    [InlineData("201", 201, CallOutcome.Success)]
    [InlineData("302", 302, CallOutcome.Success)]
    [InlineData("399", 399, CallOutcome.Success)]
    [InlineData("400", 400, CallOutcome.DeclaredError)]
    [InlineData("503", 503, CallOutcome.DeclaredError)]
    [InlineData("4XX", 422, CallOutcome.DeclaredError)]
    [InlineData("4xx", 422, CallOutcome.DeclaredError)]
    [InlineData("2XX", 204, CallOutcome.Success)]
    [InlineData("default", 500, CallOutcome.DeclaredError)]
    [InlineData("default", 200, CallOutcome.Success)]
    [InlineData("4XX", 500, CallOutcome.Undeclared)]
    [InlineData("42", 422, CallOutcome.Undeclared)]
    [InlineData("201", 200, CallOutcome.Undeclared)]
    public void A_status_is_declared_by_its_code_its_range_or_default(string written, int status, CallOutcome outcome) =>
        Assert.Equal(outcome, new DeclaredStatuses(new[] { "299", written }.ToValueList()).OutcomeOf(status));

    [Fact]
    public void An_operation_which_declares_no_response_declares_no_status() =>
        Assert.Equal(CallOutcome.Undeclared, new DeclaredStatuses([]).OutcomeOf(200));
}
