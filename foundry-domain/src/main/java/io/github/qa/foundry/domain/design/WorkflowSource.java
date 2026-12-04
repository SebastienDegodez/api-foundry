package io.github.qa.foundry.domain.design;

/**
 * The source description of a workflow (Arazzo {@code sourceDescriptions}): its
 * name ({@code order-api}) and where the contract lies beside the
 * {@code arazzo/} folder ({@code ../order-api-1.3.yaml}).
 */
public record WorkflowSource(String name, String location) {
}
