package io.github.qa.foundry.domain.design;

import java.util.Optional;

/**
 * What tells two observed responses apart before their fields (E2.16): the
 * status, and the media type of the body, none for a response without body.
 */
record ResponseShape(String status, Optional<MediaType> mediaType) {
}
