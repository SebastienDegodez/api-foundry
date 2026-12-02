package io.github.qa.foundry.application.design.port;

import io.github.qa.foundry.domain.design.DeclaredAlgorithm;
import java.util.List;

/** Which algorithms are declared, with their sources, in discovery order. */
public interface AlgorithmDeclarations {
   List<DeclaredAlgorithm> declared();
}
