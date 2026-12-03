package io.github.qa.foundry.domain.contract;

/**
 * What {@code diff.classifier v1} compares of a contract (E1.14): the version
 * it gives itself and the facts its consumers rely on. Built only by the
 * {@code ContractShapes} gateway, so no parser type reaches the classifier.
 */
public record ContractShape(ContractVersion version, ShapeFacts facts) {
}
