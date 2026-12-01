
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

    public String convert(String expression) {

        if (expression == null || expression.isBlank()) {

            throw new ConversionException(
                    "Выражение не может быть пустым"
            );
        }

        state = State.Q0;

        stack.clear();

        output.clear();

        configurationChain.setLength(0);

        remainingInput = expression;

        //boolean unaryMinusAllowed = false;

        int position = 0;

        boolean expectingOperand = true;

        addConfiguration(true);

        while (position < expression.length()) {

            char current = expression.charAt(position);

            if (Character.isWhitespace(current)) {

                position++;

                remainingInput = expression.substring(position);

                continue;
            }

            if (current == '-' && expectingOperand) {

                int nextPosition = position + 1;

                while (nextPosition < expression.length()
                        && Character.isWhitespace(expression.charAt(nextPosition))) {
                    nextPosition++;
                }

                if (nextPosition < expression.length()
                        && expression.charAt(nextPosition) == '-') {

                    throw new ConversionException(
                            "Лексическая ошибка: два знака минуса подряд"
                    );
                }

//                if (!unaryMinusAllowed) {
//
//                    throw new ConversionException(
//                            "Унарный минус допускается только после открывающей скобки"
//                    );
//                }

                position++;

                remainingInput = expression.substring(position);

                processOperator('~');

                //unaryMinusAllowed = false;

                expectingOperand = true;

                continue;
            }

            if (Character.isDigit(current) || current == '.') {

                if (!expectingOperand) {

                    throw new ConversionException(
                            "Отсутствует оператор перед числом"
                    );
                }

                int start = position;

                position = readNumber(expression, position);

                String number = expression.substring(start, position);

                remainingInput = expression.substring(position);

                processNumber(number);

                expectingOperand = false;

                //unaryMinusAllowed = false;

                continue;
            }

            if (transitions.isBinaryOperator(current)) {

                if (expectingOperand) {

                    throw new ConversionException(
                            "Некорректное расположение оператора: "
                                    + current
                    );
                }

                position++;

                remainingInput = expression.substring(position);

                processOperator(current);

                expectingOperand = true;
                //unaryMinusAllowed = false;

                continue;
            }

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

                //unaryMinusAllowed = true;

                continue;
            }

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
            //    unaryMinusAllowed = false;

                continue;
            }

            throw new ConversionException(
                    "Недопустимый символ: " + current
            );
        }

        if (expectingOperand) {

            throw new ConversionException(
                    "Выражение не может заканчиваться оператором или скобкой"
            );
        }

        if (state == State.Q_NEG) {

            throw new ConversionException(
                    "После унарного минуса должно следовать число"
            );
        }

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

    private void processNumber(String number) {

        output.write(number + " ");

        state = State.Q_AFTER_OPERAND;

        addConfiguration(false);

        if (!stack.isEmpty() && stack.peek() == '~') {

            Transition transition = new Transition(
                    State.Q_AFTER_OPERAND,
                    "",
                    "~ "
            );

            applyTransition(transition);
        }
    }

    private void processOperator(char operator) {

        boolean unary = operator == '~';

        if (unary) {

            state = State.Q_NEG;

        } else {

            state = transitions.getOperatorState(operator);
        }

        addConfiguration(false);

        if (!unary) {

            while (!stack.isEmpty()) {

                char top = stack.peek();

                if (top == 'E' || top == '(') {
                    break;
                }

                if (!isStackOperator(top)) {
                    break;
                }

                if (priority(top) < priority(operator)) {
                    break;
                }

                popOperator(state);
            }
        }

        if (stack.isEmpty()) {

            throw new ConversionException(
                    "Магазинная память неожиданно опустела"
            );
        }

        char top = stack.peek();

        State nextState = unary
                ? State.Q_NEG
                : State.Q0;

        Transition transition = new Transition(
                nextState,
                operator + String.valueOf(top),
                ""
        );

        applyTransition(transition);
    }

    private void popOperator(State nextState) {

        if (stack.isEmpty()) {

            throw new ConversionException(
                    "Магазинная память неожиданно опустела"
            );
        }

        char operator = stack.peek();

        if (!isStackOperator(operator)) {

            throw new ConversionException(
                    "Некорректный символ в магазинной памяти"
            );
        }

        Transition transition = new Transition(
                nextState,
                "",
                operator + " "
        );

        applyTransition(transition);
    }

    /*
     * Проверка принадлежности символа к операторам магазина.
     */
    private boolean isStackOperator(char operator) {

        return operator == '+'
                || operator == '-'
                || operator == '*'
                || operator == '/'
                || operator == '~';
    }

    /*
     * Определение приоритета оператора.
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
     * Обработка открывающей скобки.
     */
    private void processOpeningBracket() {

        if (stack.isEmpty()) {

            throw new ConversionException(
                    "Магазинная память неожиданно опустела"
            );
        }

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
     *
     * Операторы извлекаются до открывающей скобки.
     * Сама открывающая скобка удаляется без вывода.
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

            if (top == 'E') {

                throw new ConversionException(
                        "Закрывающая скобка без соответствующей открывающей"
                );
            }

            if (top == '(') {

                Transition transition = new Transition(
                        State.Q_AFTER_OPERAND,
                        "",
                        ""
                );

                applyTransition(transition);

                break;
            }

            if (!isStackOperator(top)) {

                throw new ConversionException(
                        "Некорректный символ в магазинной памяти"
                );
            }

            popOperator(State.Q_CLOSE);
        }
    }

    /*
     * Обработка конца входной последовательности.
     *
     * Все оставшиеся операторы извлекаются из магазина.
     * После этого удаляется начальный символ E.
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

            if (top == '(') {

                throw new ConversionException(
                        "Обнаружена незакрытая открывающая скобка"
                );
            }

            if (top == 'E') {

                Transition transition = new Transition(
                        State.Q_FINAL,
                        "",
                        ""
                );

                applyTransition(transition);

                break;
            }

            if (!isStackOperator(top)) {

                throw new ConversionException(
                        "Некорректный символ в магазинной памяти"
                );
            }

            popOperator(State.Q_END);
        }

        if (!stack.isEmpty()) {

            throw new ConversionException(
                    "После завершения работы магазин должен быть пустым"
            );
        }
    }

    /*
     * Применение перехода.
     */
    private void applyTransition(Transition transition) {

        if (stack.isEmpty()) {

            throw new ConversionException(
                    "Невозможно выполнить переход: магазин пуст"
            );
        }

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
     * Добавление конфигурации автомата.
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
     * Форматирование состояния.
     */
    private String formatState(State state) {

        return switch (state) {

            case Q0 -> "q_0";

            case Q_AFTER_OPERAND -> "q_a";

            case Q_PLUS -> "q_+";

            case Q_MINUS -> "q_-";

            case Q_MULT -> "q_*";

            case Q_DIV -> "q_{/}";

            case Q_NEG -> "q_{neg}";

            case Q_CLOSE -> "q_c";

            case Q_END -> "q_e";

            case Q_FINAL -> "q_f";
        };
    }

    private String formatStack() {

        String content = stack.getContent();

        if (content == null || content.isBlank() || content.equals("[]")) {
            return "lambda";
        }

        return content
                .replace("[", "")
                .replace("]", "")
                .replace(",", "")
                .replace(" ", "");
    }

    /*
     * Отображение пустой последовательности.
     */
    private String formatEmpty(String value) {

        if (value == null || value.isEmpty()) {
            return "lambda";
        }

        return value;
    }
}
