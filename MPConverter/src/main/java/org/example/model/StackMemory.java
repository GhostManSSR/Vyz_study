package org.example.model;

import java.util.ArrayDeque;
import java.util.ArrayList;
import java.util.Deque;
import java.util.List;

public class StackMemory {

    private final Deque<Character> stack = new ArrayDeque<>();

    public StackMemory() {
        push('E');
    }

    public void push(char symbol) {
        stack.push(symbol);
    }

    public char pop() {
        if (stack.isEmpty()) {
            throw new IllegalStateException(
                    "Попытка извлечения из пустого магазина"
            );
        }

        return stack.pop();
    }

    public char peek() {
        if (stack.isEmpty()) {
            throw new IllegalStateException(
                    "Магазинная память пуста"
            );
        }

        return stack.peek();
    }

    public boolean isEmpty() {
        return stack.isEmpty();
    }

    public boolean isBottom() {
        return stack.size() == 1 && stack.peek() == 'E';
    }

    public String getContent() {
        List<Character> content = new ArrayList<>(stack);

        return content.toString();
    }

    public void clear() {
        stack.clear();
        push('E');
    }
}
