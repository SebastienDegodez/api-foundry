package io.github.qa.foundry.application.traffic.port;

/**
 * The encoding of an OTLP export (E2.1): protobuf, as gRPC and HTTP/protobuf
 * carry it, or JSON, as HTTP/JSON carries it.
 */
public enum TraceEncoding {
   PROTOBUF, JSON
}
