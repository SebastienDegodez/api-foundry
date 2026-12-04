package io.github.qa.foundry.domain.design;

/**
 * An existing Arazzo document as Foundry receives it (E3.8): its name
 * ({@code place-and-pay-an-order.arazzo.yaml}) and its text. Untrusted and only
 * read: Foundry never writes it back nor fetches what it references.
 */
public record ArazzoDocument(String name, String content) {
}
