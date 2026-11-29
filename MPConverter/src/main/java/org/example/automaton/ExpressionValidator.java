package org.example.automaton;

import org.example.exception.ConversionException;

public class ExpressionValidator {

    public void validate(String expression) {

        if (expression == null || expression.trim().isEmpty()) {
            throw new ConversionException(
                    "Выражение не может быть пустым"
            );
        }

        int position = 0;
        int bracketBalance = 0;

        boolean expectingOperand = true;

        while (position < expression.length()) {

            char current = expression.charAt(position);

            if (Character.isWhitespace(current)) {
                position++;
                continue;
            }

            // Унарный минус
            if (current == '-' && expectingOperand) {

                int next = position + 1;

                while (next < expression.length()
                        && Character.isWhitespace(expression.charAt(next))) {
                    next++;
                }

                if (next >= expression.length()
                        || (!Character.isDigit(expression.charAt(next))
                        && expression.charAt(next) != '.')) {

                    throw new ConversionException(
                            "Унарный минус должен находиться перед числом"
                    );
                }

                position++;
                continue;
            }

            // Число
            if (Character.isDigit(current) || current == '.') {

                if (!expectingOperand) {
                    throw new ConversionException(
                            "Отсутствует оператор перед числом"
                    );
                }

                int dotCount = 0;
                int digitCount = 0;

                while (position < expression.length()) {

                    char c = expression.charAt(position);

                    if (Character.isDigit(c)) {

                        digitCount++;
                        position++;

                    } else if (c == '.') {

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

                expectingOperand = false;

                continue;
            }

            // Открывающая скобка
            if (current == '(') {

                if (!expectingOperand) {
                    throw new ConversionException(
                            "Отсутствует оператор перед открывающей скобкой"
                    );
                }

                bracketBalance++;
                position++;

                expectingOperand = true;

                continue;
            }

            // Закрывающая скобка
            if (current == ')') {

                if (bracketBalance <= 0) {
                    throw new ConversionException(
                            "Лишняя закрывающая скобка"
                    );
                }

                if (expectingOperand) {
                    throw new ConversionException(
                            "Перед закрывающей скобкой отсутствует число"
                    );
                }

                bracketBalance--;
                position++;

                expectingOperand = false;

                continue;
            }

            // Бинарные операторы
            if (current == '+'
                    || current == '-'
                    || current == '*'
                    || current == '/') {

                if (expectingOperand) {
                    throw new ConversionException(
                            "Некорректное расположение оператора: " + current
                    );
                }

                position++;

                expectingOperand = true;

                continue;
            }

            throw new ConversionException(
                    "Недопустимый символ: " + current
            );
        }

        if (bracketBalance != 0) {
            throw new ConversionException(
                    "Не все открывающие скобки закрыты"
            );
        }

        if (expectingOperand) {
            throw new ConversionException(
                    "Выражение не может заканчиваться оператором"
            );
        }
    }
}