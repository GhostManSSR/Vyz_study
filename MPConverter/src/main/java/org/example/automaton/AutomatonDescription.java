package org.example.automaton;

import java.util.List;

public class AutomatonDescription {

    private static final List<String> STACK_SYMBOLS =
            List.of("+", "-", "*", "/", "(", "E");

    private static final List<String> OPERATORS =
            List.of("+", "-", "*", "/");

    private static int priority(String operator) {

        return switch (operator) {
            case "+", "-" -> 1;
            case "*", "/" -> 2;
            default -> -1;
        };
    }

    private static String state(String operator) {

        return switch (operator) {
            case "+" -> "q_+";
            case "-" -> "q_-";
            case "*" -> "q_*";
            case "/" -> "q_{/}";

            default -> throw new IllegalArgumentException(
                    "Неизвестный оператор: " + operator
            );
        };
    }

    private static void printTransition(
            String currentState,
            String input,
            String stackTop,
            String nextState,
            String stackReplacement,
            String output
    ) {

        System.out.printf(
                "δ(%s,%s,%s)=(%s,%s,%s)%n",
                currentState,
                input,
                stackTop,
                nextState,
                stackReplacement.isEmpty() ? "lambda" : stackReplacement,
                output.isEmpty() ? "lambda" : output
        );
    }

    public static void print() {

        System.out.println();

        System.out.println("==============================================");
        System.out.println("     ФОРМАЛЬНОЕ ОПИСАНИЕ МП-ПРЕОБРАЗОВАТЕЛЯ");
        System.out.println("==============================================");

        System.out.println("\n1. Формальное описание:");

        System.out.println(
                "P = (Q, V, Z, V', δ, q0, E, F)"
        );

        System.out.println(
                "Q = {q0, q_+, q_-, q_*, q_{/}, q_c, q_e, q_f}"
        );

        System.out.println(
                "V = {num, +, -, *, /, (, )}"
        );

        System.out.println(
                "Z = {+, -, *, /, (, E}"
        );

        System.out.println(
                "V' = {num, +, -, *, /, пробел}"
        );

        System.out.println("q0 — начальное состояние");

        System.out.println("E — начальный символ магазинной памяти");

        System.out.println("F = {q_f}");

        System.out.println(
                "num может содержать отрицательное число, например -3"
        );

        System.out.println("\nПриоритеты операторов:");

        System.out.println("p(+) = 1");
        System.out.println("p(-) = 1");
        System.out.println("p(*) = 2");
        System.out.println("p(/) = 2");

        System.out.println("\n2. Функция переходов:");

        System.out.println(
                "δ(q, a, X) = (q', γ, β)"
        );

        System.out.println(
                "lambda — пустая строка"
        );

        // 2.1. Обработка чисел

        System.out.println("\n2.1. Обработка числовых лексем:");

        for (String stack : STACK_SYMBOLS) {

            printTransition(
                    "q_0", "num", stack,
                    "q_0", stack, "num пробел"
            );
        }

        // 2.2. Обработка пробелов

        System.out.println("\n2.2. Обработка пробелов:");

        for (String stack : STACK_SYMBOLS) {

            printTransition(
                    "q_0", "пробел", stack,
                    "q_0", stack, ""
            );
        }

        // 2.3. Обработка открывающей скобки

        System.out.println("\n2.3. Обработка открывающей скобки:");

        for (String stack : STACK_SYMBOLS) {

            printTransition(
                    "q_0", "(", stack,
                    "q_0", "(" + stack, ""
            );
        }

        // 2.4. Поступление операторов

        System.out.println("\n2.4. Поступление арифметических операторов:");

        for (String operator : OPERATORS) {

            for (String stack : STACK_SYMBOLS) {

                printTransition(
                        "q_0",
                        operator,
                        stack,
                        state(operator),
                        stack,
                        ""
                );
            }
        }

        // 2.5. Извлечение операторов

        System.out.println("\n2.5. Извлечение операторов из магазина:");

        for (String incomingOperator : OPERATORS) {

            String currentState = state(incomingOperator);

            for (String stackOperator : OPERATORS) {

                if (priority(stackOperator) >=
                        priority(incomingOperator)) {

                    printTransition(
                            currentState,
                            "lambda",
                            stackOperator,
                            currentState,
                            "",
                            stackOperator + " пробел"
                    );
                }
            }
        }

        // 2.6. Помещение операторов в магазин

        System.out.println("\n2.6. Помещение поступившего оператора в магазин:");

        for (String incomingOperator : OPERATORS) {

            String currentState = state(incomingOperator);

            for (String stack : STACK_SYMBOLS) {

                boolean shouldPush =
                        stack.equals("E")
                                || stack.equals("(")
                                || (
                                OPERATORS.contains(stack)
                                        && priority(stack)
                                        < priority(incomingOperator)
                        );

                if (shouldPush) {

                    printTransition(
                            currentState,
                            "lambda",
                            stack,
                            "q_0",
                            incomingOperator + stack,
                            ""
                    );
                }
            }
        }

        // 2.7. Закрывающая скобка

        System.out.println("\n2.7. Поступление закрывающей скобки:");

        for (String stack : STACK_SYMBOLS) {

            printTransition(
                    "q_0", ")", stack,
                    "q_c", stack, ""
            );
        }

        // 2.8. Извлечение операторов до открывающей скобки

        System.out.println("\n2.8. Извлечение операторов до открывающей скобки:");

        for (String operator : OPERATORS) {

            printTransition(
                    "q_c", "lambda", operator,
                    "q_c", "", operator + " пробел"
            );
        }

        // 2.9. Удаление открывающей скобки

        System.out.println("\n2.9. Удаление открывающей скобки:");

        printTransition(
                "q_c", "lambda", "(",
                "q_0", "", ""
        );

        // 2.10. Обработка конца выражения

        System.out.println("\n2.10. Обработка конца выражения:");

        for (String operator : OPERATORS) {

            printTransition(
                    "q_e", "lambda", operator,
                    "q_e", "", operator + " пробел"
            );
        }

        // 2.11. Удаление начального символа магазина

        System.out.println("\n2.11. Удаление начального символа магазина:");

        printTransition(
                "q_e", "lambda", "E",
                "q_f", "", ""
        );

        System.out.println("\n==============================================");
        System.out.println("       КОНЕЦ ОПИСАНИЯ ПРЕОБРАЗОВАТЕЛЯ");
        System.out.println("==============================================");

        System.out.println();
    }
}