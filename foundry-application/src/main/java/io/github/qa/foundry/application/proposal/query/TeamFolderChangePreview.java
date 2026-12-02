package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.proposal.query.DeliveryPreview.DiffLine;
import java.util.List;

/**
 * Read model of the pull request a team folder change would open (E5.3): the
 * file, its branch, its added and removed lines and its diff, the title and
 * body in the team space's language.
 */
public record TeamFolderChangePreview(String path, String branch, int addedLines, int removedLines, List<DiffLine> diff,
      String title, String body) {
}
