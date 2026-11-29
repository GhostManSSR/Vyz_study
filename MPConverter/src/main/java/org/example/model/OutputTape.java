package org.example.model;

public class OutputTape {

    private final StringBuilder content = new StringBuilder();

    public void write(String value) {
        content.append(value);
    }

    public String getContent() {
        return content.toString().trim();
    }

    public void clear() {
        content.setLength(0);
    }
}
