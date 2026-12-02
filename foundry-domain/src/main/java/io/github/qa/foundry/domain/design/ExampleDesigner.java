package io.github.qa.foundry.domain.design;

/**
 * Designs the examples of one technique for a REST contract (E1.2). Pure and
 * deterministic.
 */
public interface ExampleDesigner {
   ExampleDesign design(RestContract contract);
}
