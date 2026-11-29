package org.example.automaton;

import java.util.List;

public class AutomatonDescription {

    private static final List<String> STACK_SYMBOLS =
            List.of("+", "-", "*", "/", "~", "(", "E");

    private static final List<String> BINARY_OPERATORS =
            List.of("+", "-", "*", "/");

    private static final List<String> ALL_OPERATORS =
            List.of("+", "-", "*", "/", "~");

    private static int priority(String operator) {

        return switch (operator) {
            case "+", "-" -> 1;
            case "*", "/" -> 2;
            case "~" -> 3;

            default -> -1;
        };
    }

    private static String state(String operator) {

        return switch (operator) {
            case "+" -> "q_+";
            case "-" -> "q_-";
            case "*" -> "q_*";
            case "/" -> "q_{/}";
            case "~" -> "q_{neg}";

            default -> throw new IllegalArgumentException(
                    "Неизвестный оператор: " + operator
            );
        };
    }

    private static String outputOperator(String operator) {

        if (operator.equals("~")) {
            return "neg пробел";
        }

        return operator + " пробел";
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
                stackReplacement.isEmpty()
                        ? "lambda"
                        : stackReplacement,
                output.isEmpty()
                        ? "lambda"
                        : output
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
                "Q = {q0, q_a, q_+, q_-, q_*, q_{/}, q_{neg}, q_c, q_e, q_f}"
        );

        System.out.println(
                "V = {num, +, -, *, /, (, )}"
        );

        System.out.println(
                "Z = {+, -, *, /, ~, (, E}"
        );

        System.out.println(
                "V' = {num, +, -, *, /, neg}"
        );

        System.out.println("q0 — состояние ожидания операнда");

        System.out.println("q_a — состояние после обработки операнда");

        System.out.println("q_+ — обработка сложения");

        System.out.println("q_- — обработка бинарного вычитания");

        System.out.println("q_* — обработка умножения");

        System.out.println("q_{/} — обработка деления");

        System.out.println("q_{neg} — обработка унарного минуса");

        System.out.println("q_c — обработка закрывающей скобки");

        System.out.println("q_e — обработка конца выражения");

        System.out.println("q_f — заключительное состояние");

        System.out.println("E — начальный символ магазинной памяти");

        System.out.println("F = {q_f}");

        System.out.println("\nОбозначения:");

        System.out.println("num — положительная числовая лексема");

        System.out.println("~ — внутреннее обозначение унарного минуса");

        System.out.println("neg — выходное обозначение унарного минуса");

        System.out.println("lambda — пустая последовательность");

        System.out.println(
                "Пробелы во входном выражении пропускаются."
        );

        System.out.println("\nПриоритеты операторов:");

        System.out.println("p(+) = 1");

        System.out.println("p(-) = 1");

        System.out.println("p(*) = 2");

        System.out.println("p(/) = 2");

        System.out.println("p(~) = 3");

        System.out.println(
                "Унарный минус является правоассоциативным оператором."
        );

        System.out.println("\n2. Функция переходов:");

        System.out.println(
                "δ(q, a, X) = (q', γ, β)"
        );

        // 2.1. Обработка чисел

        System.out.println("\n2.1. Обработка числовых лексем:");

        for (String stack : STACK_SYMBOLS) {

            printTransition(
                    "q_0",
                    "num",
                    stack,
                    "q_a",
                    stack,
                    "num пробел"
            );
        }

        // 2.2. Поступление унарного минуса

        System.out.println("\n2.2. Поступление унарного минуса:");

        for (String stack : STACK_SYMBOLS) {

            printTransition(
                    "q_0",
                    "-",
                    stack,
                    "q_{neg}",
                    stack,
                    ""
            );
        }

        // 2.3. Помещение унарного минуса в магазин

        System.out.println("\n2.3. Помещение унарного минуса в магазин:");

        for (String stack : STACK_SYMBOLS) {

            printTransition(
                    "q_{neg}",
                    "lambda",
                    stack,
                    "q_0",
                    "~" + stack,
                    ""
            );
        }

        // 2.4. Поступление бинарных операторов

        System.out.println("\n2.4. Поступление бинарных операторов:");

        for (String operator : BINARY_OPERATORS) {

            for (String stack : STACK_SYMBOLS) {

                printTransition(
                        "q_a",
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

        for (String incomingOperator : ALL_OPERATORS) {

            for (String stackOperator : ALL_OPERATORS) {

                boolean shouldPop;

                if (incomingOperator.equals("~")) {

                    shouldPop =
                            priority(stackOperator)
                                    > priority(incomingOperator);

                } else {

                    shouldPop =
                            priority(stackOperator)
                                    >= priority(incomingOperator);
                }

                if (shouldPop) {

                    printTransition(
                            state(incomingOperator),
                            "lambda",
                            stackOperator,
                            state(incomingOperator),
                            "",
                            outputOperator(stackOperator)
                    );
                }
            }
        }

        // 2.6. Помещение бинарных операторов в магазин

        System.out.println("\n2.6. Помещение операторов в магазин:");

        for (String incomingOperator : ALL_OPERATORS) {

            for (String stack : STACK_SYMBOLS) {

                boolean shouldPush;

                if (stack.equals("E") || stack.equals("(")) {

                    shouldPush = true;

                } else if (incomingOperator.equals("~")) {

                    shouldPush =
                            ALL_OPERATORS.contains(stack)
                                    && priority(stack)
                                    <= priority(incomingOperator);

                } else {

                    shouldPush =
                            ALL_OPERATORS.contains(stack)
                                    && priority(stack)
                                    < priority(incomingOperator);
                }

                if (shouldPush) {

                    printTransition(
                            state(incomingOperator),
                            "lambda",
                            stack,
                            "q_0",
                            incomingOperator + stack,
                            ""
                    );
                }
            }
        }

        // 2.7. Обработка открывающей скобки

        System.out.println("\n2.7. Обработка открывающей скобки:");

        for (String stack : STACK_SYMBOLS) {

            printTransition(
                    "q_0",
                    "(",
                    stack,
                    "q_0",
                    "(" + stack,
                    ""
            );
        }

        // 2.8. Поступление закрывающей скобки

        System.out.println("\n2.8. Поступление закрывающей скобки:");

        for (String stack : STACK_SYMBOLS) {

            printTransition(
                    "q_a",
                    ")",
                    stack,
                    "q_c",
                    stack,
                    ""
            );
        }

        // 2.9. Извлечение операторов внутри скобок

        System.out.println("\n2.9. Извлечение операторов внутри скобок:");

        for (String operator : ALL_OPERATORS) {

            printTransition(
                    "q_c",
                    "lambda",
                    operator,
                    "q_c",
                    "",
                    outputOperator(operator)
            );
        }

        // 2.10. Удаление открывающей скобки

        System.out.println("\n2.10. Удаление открывающей скобки:");

        printTransition(
                "q_c",
                "lambda",
                "(",
                "q_a",
                "",
                ""
        );

        // 2.11. Извлечение унарного минуса после закрывающей скобки

        System.out.println(
                "\n2.11. Извлечение унарного минуса после закрывающей скобки:"
        );

        printTransition(
                "q_a",
                "lambda",
                "~",
                "q_a",
                "",
                "neg пробел"
        );

        // 2.12. Обработка конца выражения

        System.out.println("\n2.12. Обработка конца выражения:");

        for (String stack : STACK_SYMBOLS) {

            printTransition(
                    "q_a",
                    "lambda",
                    stack,
                    "q_e",
                    stack,
                    ""
            );
        }

        // 2.13. Извлечение оставшихся операторов

        System.out.println("\n2.13. Извлечение оставшихся операторов:");

        for (String operator : ALL_OPERATORS) {

            printTransition(
                    "q_e",
                    "lambda",
                    operator,
                    "q_e",
                    "",
                    outputOperator(operator)
            );
        }

        // 2.14. Удаление начального символа магазина

        System.out.println("\n2.14. Удаление начального символа магазина:");

        printTransition(
                "q_e",
                "lambda",
                "E",
                "q_f",
                "",
                ""
        );

        System.out.println("\n==============================================");
        System.out.println("       КОНЕЦ ОПИСАНИЯ ПРЕОБРАЗОВАТЕЛЯ");
        System.out.println("==============================================");

        System.out.println();
    }
}