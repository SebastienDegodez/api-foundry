package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.ApiIdentity;

/** The API a flow is bound to, and the rule that bound it (E2.4). */
public record FlowBinding(ApiIdentity api, BindingRule rule) {
}
