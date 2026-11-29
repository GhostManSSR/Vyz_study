package org.example.automaton;

public enum State {

    // Ожидание операнда
    Q0,

    // Операнд уже обработан
    Q_AFTER_OPERAND,

    // Обработка бинарных операторов
    Q_PLUS,
    Q_MINUS,
    Q_MULT,
    Q_DIV,

    Q_END,
    Q_FINAL
}
