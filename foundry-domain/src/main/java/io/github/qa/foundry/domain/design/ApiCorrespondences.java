package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.ApiIdentity;

/** An API and the names that bind flows to it (E2.4). */
public record ApiCorrespondences(ApiIdentity api, Correspondences correspondences) {
}
