package io.github.qa.foundry.application.design.port;

import io.github.qa.foundry.domain.design.FeatureDocument;
import io.github.qa.foundry.domain.design.Scenario;
import java.util.List;

/**
 * Reads the scenarios of a Gherkin feature document, in file order (E1.3). The
 * document is only read, never written.
 */
public interface ScenarioReader {
   List<Scenario> read(FeatureDocument feature);
}
