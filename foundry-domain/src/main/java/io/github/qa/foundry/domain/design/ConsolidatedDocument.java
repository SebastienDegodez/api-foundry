package io.github.qa.foundry.domain.design;

/** An OpenAPI 3.1 document consolidated from traffic, and its report. */
public record ConsolidatedDocument(DocumentMapping document, ConsolidationReport report) {
}
