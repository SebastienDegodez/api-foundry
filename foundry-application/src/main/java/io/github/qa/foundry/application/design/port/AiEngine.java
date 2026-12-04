package io.github.qa.foundry.application.design.port;

import java.util.List;
import java.util.Optional;

/**
 * The one interface of every AI engine (E4.5): the engines the instance
 * enables, and the answer of one provider about the gaps of a generation. An
 * engine the instance does not enable, a failure, a timeout or an answer that
 * is not one JSON object answers none. Its answers are untrusted: the domain
 * checks each against its field's schema.
 */
public interface AiEngine {
   List<EnabledEngine> enabled();

   Optional<AiAnswer> fill(AiQuestion question);
}
