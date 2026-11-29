package org.example.automaton;

public record Transition(
        State nextState,
        String stackReplacement,
        String output
) {
}
