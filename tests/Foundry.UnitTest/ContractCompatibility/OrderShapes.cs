using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ContractCompatibility;

/// <summary>
/// The reference contracts of the compatibility, <c>reference/order-api-1.3-compatibility/</c> (port of OrderShapes.java):
/// Order API 1.3.0 (<c>openapi.yaml</c>), whose creation of an order requires <c>customer.id</c> and
/// <c>customer.email</c> and whose responses give a <c>status</c> PENDING or PAID, and the versions Foundry may propose;
/// and their shapes as the <c>IContractShapes</c> gateway reads them (the infrastructure test classifies the same files).
/// </summary>
internal static class OrderShapes
{
    private static readonly OperationKey Create = new("POST /orders");
    private static readonly OperationKey Read = new("GET /orders/{orderId}");

    /// <summary>A version of Order API: its file and what it changes in the shape (a Java enum with a field per constant).</summary>
    internal sealed class Variant
    {
        public static readonly Variant Current = new("openapi.yaml", ["PENDING", "PAID"], ["id", "email"], true);
        public static readonly Variant PaidRemoved = new("paid-removed.yaml", ["PENDING"], ["id", "email"], true);
        public static readonly Variant EmailOptional = new("email-optional.yaml", ["PENDING", "PAID"], ["id"], true);
        public static readonly Variant ShippedAdded = new("shipped-added.yaml", ["PENDING", "PAID", "SHIPPED"], ["id", "email"], true);
        public static readonly Variant PhoneRequired = new("phone-required.yaml", ["PENDING", "PAID"], ["id", "email", "phone"], true);
        public static readonly Variant ReadRemoved = new("read-removed.yaml", ["PENDING", "PAID"], ["id", "email"], false);
        public static readonly Variant DescriptionChanged = new("description-changed.yaml", ["PENDING", "PAID"], ["id", "email"], true);

        private readonly string file;
        private readonly string[] statuses;
        private readonly string[] required;
        private readonly bool read;

        private Variant(string file, string[] statuses, string[] required, bool read)
        {
            this.file = file;
            this.statuses = statuses;
            this.required = required;
            this.read = read;
        }

        /// <summary>Its text, with the version written as given.</summary>
        public string Text(string version) =>
            ContractReferences.Read(ContractReferences.OrderApi, file).Replace("version: 1.3.0", "version: " + version, StringComparison.Ordinal);

        public ContractShape Shape(string version)
        {
            List<ShapeFact> facts = [];
            var create = FactPlace.Of(Create);
            facts.Add(Fact(create, FacetKind.Operation));
            Creation(facts, create.Request().Then("body"));
            facts.Add(Fact(create.Response("201"), FacetKind.Response));
            Order(facts, create.Response("201").Then("body"));
            if (read)
            {
                var reading = FactPlace.Of(Read);
                facts.Add(Fact(reading, FacetKind.Operation));
                var identifier = reading.Request().Then("path").Then("orderId");
                facts.AddRange([Fact(identifier, FacetKind.Parameter), Fact(identifier, FacetKind.Required), Valued(identifier, FacetKind.Type, "string")]);
                facts.Add(Fact(reading.Response("200"), FacetKind.Response));
                Order(facts, reading.Response("200").Then("body"));
                facts.Add(Fact(reading.Response("404"), FacetKind.Response));
            }
            return new ContractShape(new ContractVersion(version), new ShapeFacts(facts));
        }

        private void Creation(List<ShapeFact> facts, FactPlace body)
        {
            facts.AddRange([Fact(body, FacetKind.Required), Valued(body, FacetKind.Type, "object")]);
            var customer = body.Then("customer");
            facts.AddRange([Fact(customer, FacetKind.Property), Fact(customer, FacetKind.Required), Valued(customer, FacetKind.Type, "object")]);
            foreach (var name in new[] { "id", "email", "phone" })
            {
                CustomerProperty(facts, customer.Then(name), name);
            }
        }

        private void CustomerProperty(List<ShapeFact> facts, FactPlace property, string name)
        {
            if (!required.Contains(name) && name == "phone")
            {
                return;
            }
            facts.AddRange([Fact(property, FacetKind.Property), Valued(property, FacetKind.Type, "string")]);
            if (required.Contains(name))
            {
                facts.Add(Fact(property, FacetKind.Required));
            }
        }

        private void Order(List<ShapeFact> facts, FactPlace body)
        {
            facts.Add(Valued(body, FacetKind.Type, "object"));
            facts.AddRange(
            [
                Fact(body.Then("orderId"), FacetKind.Property),
                Valued(body.Then("orderId"), FacetKind.Type, "string"),
                Fact(body.Then("status"), FacetKind.Property),
                Valued(body.Then("status"), FacetKind.Type, "string"),
                Fact(body.Then("status"), FacetKind.Enumeration),
            ]);
            facts.AddRange(statuses.Select(status => Valued(body.Then("status"), FacetKind.EnumValue, status)));
        }
    }

    private static ShapeFact Fact(FactPlace place, FacetKind kind) => new(place, Facet.Of(kind));

    private static ShapeFact Valued(FactPlace place, FacetKind kind, string value) => new(place, new Facet(kind, value));
}
