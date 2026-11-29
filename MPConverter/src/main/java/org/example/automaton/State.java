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

    // Обработка унарного минуса
    Q_NEG,

    // Обработка скобок и завершения
    Q_CLOSE,
    Q_END,
    Q_FINAL
}