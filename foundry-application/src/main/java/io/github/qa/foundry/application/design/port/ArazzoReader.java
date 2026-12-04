package io.github.qa.foundry.application.design.port;

import io.github.qa.foundry.domain.design.ArazzoDocument;
import io.github.qa.foundry.domain.design.WrittenWorkflows;

/**
 * Gateway: « Read the workflows of this existing Arazzo document. » (E3.8):
 * each workflow's id and steps, each step's {@code stepId}, its
 * {@code operationId} or {@code operationPath}, its parameter values, outputs
 * and success criteria as written. The document is untrusted: bounded, checked
 * by {@code arazzo-1.1} first, and nothing it references is fetched. Refuses a
 * document it cannot read so with {@link ArazzoNotReadable}.
 */
public interface ArazzoReader {
   WrittenWorkflows read(ArazzoDocument document);
}
