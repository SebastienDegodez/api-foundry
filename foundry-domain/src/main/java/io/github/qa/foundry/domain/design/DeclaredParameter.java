package io.github.qa.foundry.domain.design;

/** A parameter an operation declares: its name and where it goes. */
public record DeclaredParameter(String name, ParameterPlace place) {
}
