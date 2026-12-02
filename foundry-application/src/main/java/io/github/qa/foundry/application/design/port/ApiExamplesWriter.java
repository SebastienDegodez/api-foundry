package io.github.qa.foundry.application.design.port;

import io.github.qa.foundry.domain.design.ExampleSet;
import io.github.qa.foundry.domain.shared.ApiIdentity;

/**
 * Writes examples as the APIExamples v1alpha1 file of an API and returns the
 * file content.
 */
public interface ApiExamplesWriter {
   String write(ApiIdentity api, ExampleSet examples);
}
