package io.github.qa.foundry.domain.design;

/** The bodies of an observed call, each read member by member (E2.16). */
record ObservedBodies(ObservedDocument request, ObservedDocument response) {
}
