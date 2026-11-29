package org.example.automaton;

import org.example.exception.ConversionException;

public class TransitionFunction {

    private static int priority(char operator) {

        return switch (operator) {
            case '+', '-' -> 1;
            case '*', '/' -> 2;
            default -> -1;
        };
    }

    public boolean isOperator(char symbol) {

        return symbol == '+'
                || symbol == '-'
                || symbol == '*'
                || symbol == '/';
    }

    public State getOperatorState(char operator) {

        return switch (operator) {
            case '+' -> State.Q_PLUS;
            case '-' -> State.Q_MINUS;
            case '*' -> State.Q_MULT;
            case '/' -> State.Q_DIV;

            default -> throw new ConversionException(
                    "Неизвестный оператор: " + operator
            );
        };
    }

    /*
     * Извлечение операторов при поступлении нового оператора.
     *
     * Оператор извлекается, если его приоритет
     * больше или равен приоритету поступившего оператора.
     *
     * Вершина магазина заменяется на пустую строку.
     */

    public Transition lambdaOperator(
            State state,
            char stackTop
    ) {

        if (!isOperator(stackTop)) {
            return null;
        }

        char incomingOperator = switch (state) {
            case Q_PLUS -> '+';
            case Q_MINUS -> '-';
            case Q_MULT -> '*';
            case Q_DIV -> '/';

            default -> throw new ConversionException(
                    "Некорректное состояние оператора"
            );
        };

        if (priority(stackTop) >= priority(incomingOperator)) {

            return new Transition(
                    state,
                    "",
                    stackTop + " "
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

        char incomingOperator = switch (state) {
            case Q_PLUS -> '+';
            case Q_MINUS -> '-';
            case Q_MULT -> '*';
            case Q_DIV -> '/';

            default -> throw new ConversionException(
                    "Невозможно определить поступивший оператор"
            );
        };

        boolean canPush =
                stackTop == 'E'
                        || stackTop == '('
                        || (
                        isOperator(stackTop)
                                && priority(stackTop)
                                < priority(incomingOperator)
                );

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
     * Извлечение операторов при закрывающей скобке.
     */

    public Transition lambdaClose(char stackTop) {

        if (isOperator(stackTop)) {

            return new Transition(
                    State.Q_CLOSE,
                    "",
                    stackTop + " "
            );
        }

        if (stackTop == '(') {

            return new Transition(
                    State.Q0,
                    "",
                    ""
            );
        }

        return null;
    }

    /*
     * Извлечение операторов при завершении выражения.
     */

    public Transition lambdaEnd(char stackTop) {

        if (isOperator(stackTop)) {

            return new Transition(
                    State.Q_END,
                    "",
                    stackTop + " "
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