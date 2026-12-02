package io.github.qa.foundry.domain.proposal;

/** Where a check found something: the document and the detail it names. */
public record FindingTarget(DocumentPath path, FindingDetail detail) {
}
