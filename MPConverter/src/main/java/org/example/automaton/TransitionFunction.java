package org.example.automaton;

import org.example.exception.ConversionException;

public class TransitionFunction {

    /*
     * Проверка бинарного оператора.
     */
    public boolean isBinaryOperator(char symbol) {

        return symbol == '+'
                || symbol == '-'
                || symbol == '*'
                || symbol == '/';
    }

    /*
     * Проверка оператора, который может находиться в магазине.
     */
    public boolean isStackOperator(char symbol) {

        return isBinaryOperator(symbol)
                || symbol == '~';
    }

    /*
     * Приоритет операторов.
     */
    private int priority(char operator) {

        return switch (operator) {
            case '+', '-' -> 1;
            case '*', '/' -> 2;
            case '~' -> 3;

            default -> -1;
        };
    }

    /*
     * Получение состояния для поступившего оператора.
     */
    public State getOperatorState(char operator) {

        return switch (operator) {
            case '+' -> State.Q_PLUS;
            case '-' -> State.Q_MINUS;
            case '*' -> State.Q_MULT;
            case '/' -> State.Q_DIV;
            case '~' -> State.Q_NEG;

            default -> throw new ConversionException(
                    "Неизвестный оператор: " + operator
            );
        };
    }

    /*
     * Определение поступившего оператора по состоянию.
     */
    private char getIncomingOperator(State state) {

        return switch (state) {
            case Q_PLUS -> '+';
            case Q_MINUS -> '-';
            case Q_MULT -> '*';
            case Q_DIV -> '/';
            case Q_NEG -> '~';

            default -> throw new ConversionException(
                    "Некорректное состояние оператора"
            );
        };
    }

    /*
     * Представление оператора на выходной ленте.
     */
    private String getOutputOperator(char operator) {

        if (operator == '~') {
            return "neg ";
        }

        return operator + " ";
    }

    /*
     * Извлечение операторов из магазина.
     *
     * Для бинарных операторов:
     * извлекаются операторы с большим или равным приоритетом.
     *
     * Для унарного минуса:
     * извлекаются только операторы с большим приоритетом.
     * Одинаковые унарные операторы сохраняются в магазине,
     * поскольку унарный минус правоассоциативен.
     */
    public Transition lambdaOperator(
            State state,
            char stackTop
    ) {

        if (!isStackOperator(stackTop)) {
            return null;
        }

        char incomingOperator = getIncomingOperator(state);

        boolean shouldPop;

        if (incomingOperator == '~') {

            shouldPop =
                    priority(stackTop) > priority(incomingOperator);

        } else {

            shouldPop =
                    priority(stackTop) >= priority(incomingOperator);
        }

        if (shouldPop) {

            return new Transition(
                    state,
                    "",
                    getOutputOperator(stackTop)
            );
        }

        return null;
    }

    /*
     * Помещение поступившего оператора в магазин.
     */
    public Transition pushOperator(
            State state,
            char stackTop
    ) {

        char incomingOperator = getIncomingOperator(state);

        boolean canPush;

        if (!isStackOperator(stackTop)) {

            canPush = stackTop == 'E' || stackTop == '(';

        } else if (incomingOperator == '~') {

            canPush =
                    priority(stackTop) <= priority(incomingOperator);

        } else {

            canPush =
                    priority(stackTop) < priority(incomingOperator);
        }

        if (!canPush) {
            return null;
        }

        return new Transition(
                State.Q0,
                incomingOperator + String.valueOf(stackTop),
                ""
        );
    }

    /*
     * Извлечение операторов при обработке закрывающей скобки.
     */
    public Transition lambdaClose(
            State currentState,
            char stackTop
    ) {

        if (isStackOperator(stackTop)) {

            return new Transition(
                    currentState,
                    "",
                    getOutputOperator(stackTop)
            );
        }

        if (stackTop == '(') {

            return new Transition(
                    State.Q_AFTER_OPERAND,
                    "",
                    ""
            );
        }

        return null;
    }

    /*
     * Извлечение оставшихся операторов при завершении выражения.
     */
    public Transition lambdaEnd(char stackTop) {

        if (isStackOperator(stackTop)) {

            return new Transition(
                    State.Q_END,
                    "",
                    getOutputOperator(stackTop)
            );
        }

        if (stackTop == 'E') {

            return new Transition(
                    State.Q_FINAL,
                    "",
                    ""
            );
        }

        return null;
    }
}