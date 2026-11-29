package org.example.automaton;

import org.example.exception.ConversionException;
import org.example.model.OutputTape;
import org.example.model.StackMemory;

public class PushdownTransducer {

    private State state;

    private final TransitionFunction transitions;
    private final StackMemory stack;
    private final OutputTape output;

    private final boolean showSteps;

    private String remainingInput = "";

    private final StringBuilder configurationChain =
            new StringBuilder();

    public PushdownTransducer() {
        this(true);
    }

    public PushdownTransducer(boolean showSteps) {

        this.state = State.Q0;

        this.transitions = new TransitionFunction();

        this.stack = new StackMemory();

        this.output = new OutputTape();

        this.showSteps = showSteps;
    }

    /*
     * Основной метод преобразования выражения в ОПЗ.
     */

    public String convert(String expression) {

        if (expression == null || expression.isBlank()) {
            throw new ConversionException(
                    "Выражение не может быть пустым"
            );
        }

        // Подготовка автомата к преобразованию
        state = State.Q0;

        stack.clear();

        output.clear();

        configurationChain.setLength(0);

        remainingInput = expression;

        addConfiguration(true);

        int position = 0;

        boolean expectingOperand = true;

        while (position < expression.length()) {

            char current = expression.charAt(position);

            // Пропуск пробелов
            if (Character.isWhitespace(current)) {

                position++;

                remainingInput = expression.substring(position);

                continue;
            }

            /*
             * Определение унарного минуса.
             *
             * Унарный минус распознаётся, если:
             * 1. Ожидается операнд.
             * 2. Следующий непробельный символ — цифра или точка.
             */

            boolean unaryMinus = false;

            if (current == '-' && expectingOperand) {

                int next = position + 1;

                while (next < expression.length()
                        && Character.isWhitespace(expression.charAt(next))) {

                    next++;
                }

                unaryMinus = next < expression.length()
                        && (
                        Character.isDigit(expression.charAt(next))
                                || expression.charAt(next) == '.'
                );
            }

            // Обработка числовой лексемы
            if (Character.isDigit(current)
                    || current == '.'
                    || unaryMinus) {

                if (!expectingOperand) {
                    throw new ConversionException(
                            "Отсутствует оператор перед числом"
                    );
                }

                String number;

                if (unaryMinus) {

                    position++;

                    // Пропуск пробелов после унарного минуса
                    while (position < expression.length()
                            && Character.isWhitespace(expression.charAt(position))) {

                        position++;
                    }

                    int start = position;

                    position = readNumber(expression, position);

                    number = "-" + expression.substring(start, position);

                } else {

                    int start = position;

                    position = readNumber(expression, position);

                    number = expression.substring(start, position);
                }

                remainingInput = expression.substring(position);

                processNumber(number);

                expectingOperand = false;

                continue;
            }

            // Обработка бинарного оператора
            if (transitions.isOperator(current)) {

                if (expectingOperand) {
                    throw new ConversionException(
                            "Некорректное расположение оператора: " + current
                    );
                }

                position++;

                remainingInput = expression.substring(position);

                processOperator(current);

                expectingOperand = true;

                continue;
            }

            // Открывающая скобка
            if (current == '(') {

                if (!expectingOperand) {
                    throw new ConversionException(
                            "Отсутствует оператор перед открывающей скобкой"
                    );
                }

                position++;

                remainingInput = expression.substring(position);

                processOpeningBracket();

                expectingOperand = true;

                continue;
            }

            // Закрывающая скобка
            if (current == ')') {

                if (expectingOperand) {
                    throw new ConversionException(
                            "Перед закрывающей скобкой отсутствует операнд"
                    );
                }

                position++;

                remainingInput = expression.substring(position);

                processClosingBracket();

                expectingOperand = false;

                continue;
            }

            throw new ConversionException(
                    "Недопустимый символ: " + current
            );
        }

        // Обработка конца входной последовательности
        remainingInput = "";

        processEnd();

        if (showSteps) {

            System.out.println();

            System.out.println(
                    "ЦЕПОЧКА КОНФИГУРАЦИЙ МП-ПРЕОБРАЗОВАТЕЛЯ:"
            );

            System.out.println();

            System.out.println(configurationChain);
        }

        return output.getContent();
    }

    /*
     * Считывание числовой лексемы.
     */

    private int readNumber(String expression, int position) {

        int dotCount = 0;
        int digitCount = 0;

        while (position < expression.length()) {

            char current = expression.charAt(position);

            if (Character.isDigit(current)) {

                digitCount++;

                position++;

            } else if (current == '.') {

                dotCount++;

                if (dotCount > 1) {
                    throw new ConversionException(
                            "Некорректное число: несколько десятичных точек"
                    );
                }

                position++;

            } else {
                break;
            }
        }

        if (digitCount == 0) {
            throw new ConversionException(
                    "Некорректная числовая лексема"
            );
        }

        return position;
    }

    /*
     * Обработка числовой лексемы.
     * Магазин не изменяется.
     */

    private void processNumber(String number) {

        output.write(number + " ");

        addConfiguration(false);
    }

    /*
     * Обработка входящего бинарного оператора.
     */

    private void processOperator(char operator) {

        state = transitions.getOperatorState(operator);

        addConfiguration(false);

        // Извлечение операторов с большим или равным приоритетом
        while (true) {

            char top = stack.peek();

            Transition transition =
                    transitions.lambdaOperator(state, top);

            if (transition == null) {
                break;
            }

            applyTransition(transition);
        }

        // Помещение поступившего оператора в магазин
        Transition transition =
                transitions.pushOperator(state, stack.peek());

        if (transition == null) {

            throw new ConversionException(
                    "Не удалось поместить оператор в магазин"
            );
        }

        applyTransition(transition);
    }

    /*
     * Обработка открывающей скобки.
     */

    private void processOpeningBracket() {

        char top = stack.peek();

        Transition transition = new Transition(
                State.Q0,
                "(" + top,
                ""
        );

        applyTransition(transition);
    }

    /*
     * Обработка закрывающей скобки.
     */

    private void processClosingBracket() {

        state = State.Q_CLOSE;

        addConfiguration(false);

        while (true) {

            if (stack.isEmpty()) {
                throw new ConversionException(
                        "Закрывающая скобка без соответствующей открывающей"
                );
            }

            char top = stack.peek();

            Transition transition =
                    transitions.lambdaClose(top);

            if (transition == null) {

                throw new ConversionException(
                        "Закрывающая скобка без соответствующей открывающей"
                );
            }

            applyTransition(transition);

            // Открывающая скобка также удалена
            if (top == '(') {
                break;
            }
        }
    }

    /*
     * Обработка конца входной последовательности.
     */

    private void processEnd() {

        state = State.Q_END;

        addConfiguration(false);

        while (true) {

            if (stack.isEmpty()) {
                throw new ConversionException(
                        "Магазин опустел до завершения работы"
                );
            }

            char top = stack.peek();

            Transition transition =
                    transitions.lambdaEnd(top);

            if (transition == null) {

                throw new ConversionException(
                        "Обнаружена незакрытая открывающая скобка"
                );
            }

            applyTransition(transition);

            if (state == State.Q_FINAL) {
                break;
            }
        }

        if (!stack.isEmpty()) {

            throw new ConversionException(
                    "После завершения работы магазин должен быть пустым"
            );
        }
    }

    /*
     * Применение перехода к конфигурации автомата.
     *
     * 1. Удаляется вершина магазина.
     * 2. Записываются символы замены.
     * 3. Добавляется выходная строка.
     * 4. Меняется состояние автомата.
     */

    private void applyTransition(Transition transition) {

        stack.pop();

        String replacement = transition.stackReplacement();

        for (int i = replacement.length() - 1; i >= 0; i--) {

            stack.push(replacement.charAt(i));
        }

        output.write(transition.output());

        state = transition.nextState();

        addConfiguration(false);
    }

    /*
     * Добавление текущей конфигурации в цепочку.
     */

    private void addConfiguration(boolean first) {

        if (!showSteps) {
            return;
        }

        if (!first) {
            configurationChain.append(" ⊢ ");
        }

        configurationChain.append("(")
                .append(formatState(state))
                .append(", ")
                .append(formatEmpty(remainingInput))
                .append(", ")
                .append(formatStack())
                .append(", ")
                .append(formatEmpty(output.getContent()))
                .append(")");
    }

    /*
     * Преобразование состояния в математическую запись.
     */

    private String formatState(State state) {

        return switch (state) {

            case Q0 -> "q_0";

            case Q_PLUS -> "q_+";

            case Q_MINUS -> "q_-";

            case Q_MULT -> "q_*";

            case Q_DIV -> "q_{/}";

            case Q_CLOSE -> "q_c";

            case Q_END -> "q_e";

            case Q_FINAL -> "q_f";
        };
    }

    /*
     * Форматирование содержимого магазинной памяти.
     */

    private String formatStack() {

        String content = stack.getContent();

        return content
                .replace("[", "")
                .replace("]", "")
                .replace(",", "")
                .replace(" ", "");
    }

    /*
     * Пустая последовательность отображается символом lambda.
     */

    private String formatEmpty(String value) {

        if (value == null || value.isEmpty()) {
            return "lambda";
        }

        return value;
    }
}