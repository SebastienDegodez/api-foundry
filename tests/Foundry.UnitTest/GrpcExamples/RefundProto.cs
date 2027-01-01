using Foundry.Domain.Design;

namespace Foundry.UnitTest.GrpcExamples;

/// <summary>The <c>.proto</c> file of the scenarios: a refund asked for a reason of an enumeration, and a method that gives a stream.</summary>
internal static class RefundProto
{
    internal const string Service = "acme.payments.v1.RefundService";
    internal const string FileName = "refund-service.proto";

    /// <summary>The file, with the methods, the types and the fields of a request given besides.</summary>
    internal static ContractDocument File(string methods = "", string types = "", string fields = "") => new(FileName, $$"""
        syntax = "proto3";
        package acme.payments.v1;

        import "google/protobuf/any.proto";
        import "google/protobuf/duration.proto";
        import "google/protobuf/empty.proto";
        import "google/protobuf/struct.proto";
        import "google/protobuf/timestamp.proto";
        import "google/protobuf/wrappers.proto";

        // Rembourse les paiements d'un client
        service RefundService {
          rpc CreateRefund (RefundRequest) returns (Refund);
          rpc WatchRefunds (WatchRequest) returns (stream Refund);
          {{methods}}
        }

        message RefundRequest {
          string payment_id = 1;
          RefundReason reason = 2;
          {{fields}}
        }

        message Refund {
          string refund_id = 1;
          RefundReason reason = 2;
          string city = 3;
        }

        message WatchRequest {
          string payment_id = 1;
        }

        enum RefundReason {
          REFUND_REASON_UNSPECIFIED = 0;
          REFUND_REASON_DUPLICATE = 1;
          REFUND_REASON_DAMAGED = 2;
        }
        {{types}}
        """);
}
