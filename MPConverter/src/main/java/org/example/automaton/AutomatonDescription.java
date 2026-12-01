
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
            case "/" -> "q_/";
            case "~" -> "q_neg";
            default -> throw new IllegalArgumentException(
                    "Неизвестный оператор: " + operator
            );
        };
    }

    private static String outputOperator(String operator) {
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

    // --------------------------------------------------
    // 1. КС-ГРАММАТИКА
    // --------------------------------------------------


    public static void printGrammar() {
        System.out.println("==============================================");
        System.out.println("              КС-ГРАММАТИКА");
        System.out.println("==============================================");

        System.out.println("\nФормальное описание:");
        System.out.println("G = (VN, VT, P, E)");
        System.out.println("VN = {E, T, F, U}");
        System.out.println("VT = {num, +, -, *, /, (, )}");

        System.out.println("\nПравила:");
        System.out.println("(1) E -> E + T | E - T | T");
        System.out.println("(2) T -> T * F | T / F | F");
        System.out.println("(3) F -> ( E ) | num | - num ");

        System.out.println();
    }

    public static void printControlScheme() {
        System.out.println("==============================================");
        System.out.println("          СУ-СХЕМА ПЕРЕВОДА В ОПЗ");
        System.out.println("==============================================");

        System.out.println("\nФормальное описание:");
        System.out.println("T = (N, VT, V', R, E)");
        System.out.println("N = {E, T, F}");
        System.out.println("VT = {num, +, -, *, /, (, )}");
        System.out.println("V' = {num, +, -, *, /, ~, пробел}");

        System.out.println("\nПравила преобразования:");
        System.out.println("(1)  E -> E + T, E T +");
        System.out.println("(2)  E -> E - T, E T -");
        System.out.println("(3)  E -> T, T");
        System.out.println("(4)  T -> T * F, T F *");
        System.out.println("(5)  T -> T / F, T F /");
        System.out.println("(6)  T -> F, F");
        System.out.println("(7)  F -> - num, num ~");
        System.out.println("(8)  F -> ( E ), E");
        System.out.println("(9)  F -> num, num");
        System.out.println();
    }


    // --------------------------------------------------
    // 3. ОПИСАНИЕ УПРАВЛЯЮЩЕЙ СХЕМЫ
    // --------------------------------------------------

    private static void printControlPrinciple() {

        System.out.println("\n==============================================");
        System.out.println("        ПРИНЦИП РАБОТЫ ПРЕОБРАЗОВАТЕЛЯ");
        System.out.println("==============================================");

        System.out.println(
                "1. Числовые лексемы сразу записываются в выход."
        );

        System.out.println(
                "2. Операторы помещаются в магазин с учетом приоритета."
        );

        System.out.println(
                "3. При поступлении бинарного оператора "
                        + "извлекаются операторы с более высоким "
                        + "или равным приоритетом."
        );

        System.out.println(
                "4. Унарный минус помещается в магазин "
                        + "без немедленного вывода."
        );

        System.out.println(
                "5. При открывающей скобке в магазин помещается '(' ."
        );

        System.out.println(
                "6. При закрывающей скобке операторы извлекаются "
                        + "до открывающей скобки."
        );

        System.out.println(
                "7. После закрывающей скобки извлекается "
                        + "оставшийся унарный минус."
        );

        System.out.println(
                "8. После завершения входной последовательности "
                        + "извлекаются все оставшиеся операторы."
        );

        System.out.println(
                "9. Полученная последовательность представляет ОПЗ."
        );
    }

    // --------------------------------------------------
    // 4. ФОРМАЛЬНОЕ ОПИСАНИЕ МП-ПРЕОБРАЗОВАТЕЛЯ
    // --------------------------------------------------

    public static void print() {

        printGrammar();

        printControlScheme();

//        printControlPrinciple();

        System.out.println("\n==============================================");
        System.out.println("     ФОРМАЛЬНОЕ ОПИСАНИЕ МП-ПРЕОБРАЗОВАТЕЛЯ");
        System.out.println("==============================================");

        System.out.println("\n1. Формальное описание:");

        System.out.println(
                "P = (Q, V, Z, V', δ, q0, E, F)"
        );

        System.out.println(
                "Q = {q0, qa, q_+, q_-, q_*, q_/, "
                        + "q_neg, qc, qe, qf}"
        );

        System.out.println(
                "V = {num, +, -, *, /, (, )}"
        );

        System.out.println(
                "Z = {+, -, *, /, ~, (, E}"
        );

        System.out.println(
                "V' = {num, +, -, *, /, ~, пробел}"
        );

        System.out.println("q0 — ожидание операнда");
        System.out.println("qa — обработка оператора после операнда");
        System.out.println("q_+ — обработка сложения");
        System.out.println("q_- — обработка бинарного вычитания");
        System.out.println("q_* — обработка умножения");
        System.out.println("q_/ — обработка деления");
        System.out.println("q_neg — обработка унарного минуса");
        System.out.println("qc — обработка закрывающей скобки");
        System.out.println("qe — обработка конца выражения");
        System.out.println("qf — заключительное состояние");

        System.out.println("E — начальный символ магазинной памяти");
        System.out.println("F = {qf}");

        System.out.println(
                "Пробелы во входном выражении пропускаются."
        );

        System.out.println("\nПриоритеты операторов:");

        System.out.println("p(+) = 1");
        System.out.println("p(-) = 1");
        System.out.println("p(*) = 2");
        System.out.println("p(/) = 2");
        System.out.println("p(~) = 3");

        System.out.println("\n2. Функция переходов:");

        System.out.println(
                "δ(q, a, X) = (q', γ, β)"
        );


        // 2.1. Обработка числовых лексем без унарного минуса


// 2.1. Обработка обычных числовых лексем
        System.out.println("\n2.1. Обработка числовых лексем:");

        for (String stack : STACK_SYMBOLS) {
            printTransition(
                    "q0", "num", stack,
                    "qa", stack, "num пробел"
            );
        }

// 2.2. Поступление унарного минуса
// Унарный минус допускается только при открывающей скобке
        System.out.println("\n2.2. Поступление унарного минуса:");

        printTransition(
                "q0", "-", "(",
                "q_neg", "(", ""
        );

// 2.3. Помещение унарного минуса в магазин
        System.out.println("\n2.3. Помещение унарного минуса в магазин:");

        printTransition(
                "q_neg", "lambda", "(",
                "q_neg", "~(", ""
        );

// 2.4. Обработка числа после унарного минуса
        System.out.println("\n2.4. Обработка числа после унарного минуса:");

        printTransition(
                "q_neg", "num", "~",
                "qa", "~", "num пробел"
        );

// 2.5. Извлечение унарного минуса после числа
        System.out.println("\n2.5. Извлечение унарного минуса:");

        printTransition(
                "qa", "lambda", "~",
                "qa", "", outputOperator("~")
        );

// 2.6. Поступление бинарных операторов
        System.out.println("\n2.6. Поступление бинарных операторов:");

        for (String operator : BINARY_OPERATORS) {
            for (String stack : STACK_SYMBOLS) {
                printTransition(
                        "qa",
                        operator,
                        stack,
                        state(operator),
                        stack,
                        ""
                );
            }
        }

// 2.7. Извлечение операторов с учетом приоритетов
        System.out.println("\n2.7. Извлечение операторов из магазина:");

        for (String incomingOperator : BINARY_OPERATORS) {
            for (String stackOperator : ALL_OPERATORS) {

                boolean shouldPop =
                        priority(stackOperator) >= priority(incomingOperator);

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

// 2.8. Помещение бинарных операторов в магазин
        System.out.println("\n2.8. Помещение бинарных операторов в магазин:");

        for (String incomingOperator : BINARY_OPERATORS) {
            for (String stack : STACK_SYMBOLS) {

                boolean shouldPush;

                if (stack.equals("E") || stack.equals("(")) {
                    shouldPush = true;
                } else {
                    shouldPush =
                            ALL_OPERATORS.contains(stack)
                                    && priority(stack) < priority(incomingOperator);
                }

                if (shouldPush) {
                    printTransition(
                            state(incomingOperator),
                            "lambda",
                            stack,
                            "q0",
                            incomingOperator + stack,
                            ""
                    );
                }
            }
        }

// 2.9. Обработка открывающей скобки
        System.out.println("\n2.9. Обработка открывающей скобки:");

        for (String stack : STACK_SYMBOLS) {
            printTransition(
                    "q0", "(", stack,
                    "q0", "(" + stack, ""
            );
        }

// 2.10. Поступление закрывающей скобки
        System.out.println("\n2.10. Поступление закрывающей скобки:");

        for (String stack : STACK_SYMBOLS) {
            if (stack.equals("E")) {
                continue;
            }

            printTransition(
                    "qa", ")", stack,
                    "qc", stack, ""
            );
        }

// 2.11. Извлечение операторов внутри скобок
        System.out.println("\n2.11. Извлечение операторов внутри скобок:");

        for (String operator : ALL_OPERATORS) {
            printTransition(
                    "qc", "lambda", operator,
                    "qc", "", outputOperator(operator)
            );
        }

// 2.12. Удаление открывающей скобки
        System.out.println("\n2.12. Удаление открывающей скобки:");

        printTransition(
                "qc", "lambda", "(",
                "qa", "", ""
        );

// 2.13. Переход к обработке конца выражения
        System.out.println("\n2.13. Обработка конца выражения:");

        for (String stack : STACK_SYMBOLS) {
            printTransition(
                    "qa", "lambda", stack,
                    "qe", stack, ""
            );
        }

// 2.14. Извлечение оставшихся операторов
        System.out.println("\n2.14. Извлечение оставшихся операторов:");

        for (String operator : ALL_OPERATORS) {
            printTransition(
                    "qe", "lambda", operator,
                    "qe", "", outputOperator(operator)
            );
        }

// 2.15. Удаление начального символа магазина
        System.out.println("\n2.15. Удаление начального символа магазина:");

        printTransition(
                "qe", "lambda", "E",
                "qf", "", ""
        );

        System.out.println("\n==============================================");
        System.out.println("       КОНЕЦ ОПИСАНИЯ ПРЕОБРАЗОВАТЕЛЯ");
        System.out.println("==============================================");

        System.out.println();

    }
}
