package org.example;

import org.example.automaton.AutomatonDescription;
import org.example.automaton.ExpressionValidator;
import org.example.automaton.PushdownTransducer;
import org.example.exception.ConversionException;

import java.util.Scanner;

public class Main {

    public static void main(String[] args) {

        Scanner scanner = new Scanner(System.in);

        // Вывод формального описания автомата
        AutomatonDescription.print();

        System.out.println("======================================");
        System.out.println("       МП-ПРЕОБРАЗОВАТЕЛЬ В ОПЗ");
        System.out.println("======================================");

        System.out.print("Введите арифметическое выражение: ");

        String expression = scanner.nextLine();

        try {

            // Проверка входного выражения
            ExpressionValidator validator =
                    new ExpressionValidator();

            validator.validate(expression);

            // Создание и запуск автомата
            PushdownTransducer transducer =
                    new PushdownTransducer(true);

            String result = transducer.convert(expression);

            System.out.println();

            System.out.println("======================================");

            System.out.println(
                    "Исходное выражение: " + expression
            );

            System.out.println(
                    "Обратная польская запись: " + result
            );

            System.out.println("======================================");

        } catch (ConversionException e) {

            System.out.println();

            System.out.println("ОШИБКА: " + e.getMessage());

        } catch (Exception e) {

            System.out.println();

            System.out.println(
                    "Внутренняя ошибка: " + e.getMessage()
            );

            e.printStackTrace();

        } finally {

            scanner.close();
        }
    }
}
