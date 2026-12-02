package io.github.qa.foundry.application.design.port;

import io.github.qa.foundry.domain.shared.RepositoryBranch;
import java.util.List;

/**
 * Gateway to the files of a git branch (E5.6): « Which files does this branch
 * hold? » Their paths, none when the forge's identity does not reach the
 * repository or the branch; {@link RepositoryUnavailable} when the forge does
 * not answer.
 */
@FunctionalInterface
public interface RepositoryContractFiles {
   List<String> filesOn(RepositoryBranch branch);
}
