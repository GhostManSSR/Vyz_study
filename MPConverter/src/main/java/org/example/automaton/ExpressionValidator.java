package org.example.automaton;

import org.example.exception.ConversionException;

public class ExpressionValidator {

    public void validate(String expression) {

        if (expression == null || expression.isBlank()) {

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

                expectingOperand = true;

                position++;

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
                            "Перед закрывающей скобкой отсутствует операнд"
                    );
                }

                bracketBalance--;

                expectingOperand = false;

                position++;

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

                expectingOperand = true;

                position++;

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