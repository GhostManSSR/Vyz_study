package org.example.automaton;

public enum State {
    Q0,     // Начальное состояние
    Q_PLUS, // Обработка +
    Q_MINUS,// Обработка -
    Q_MULT, // Обработка *
    Q_DIV,  // Обработка /
    Q_CLOSE,// Обработка закрывающей скобки
    Q_END,  // Обработка конца выражения
    Q_FINAL // Завершающее состояние
}