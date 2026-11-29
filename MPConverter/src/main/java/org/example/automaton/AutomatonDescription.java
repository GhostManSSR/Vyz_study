package org.example.automaton;

public class AutomatonDescription {
    public static void print() {
        System.out.println("""
                P = (Q, V, Z, V', δ, q0, E, {q_f})
                Q = {q0, q_a, q_+, q_-, q_*, q_{/}, q_e, q_f}
                V = {num, +, -, *, /, #}, Z = {E, +, -, *, /}
                V' = {num, +, -, *, /, пробел}
                num — числовая лексема, # — служебный конец ввода.
                Пробельные символы между лексемами пропускаются.
                o,t — бинарные операторы, X — любой символ магазина.
                p(+)=p(-)=1, p(*)=p(/)=2. λ — пустая цепочка.

                δ(q0,num,X) = (q_a,X,num пробел)
                δ(q_a,o,X) = (q_o,X,λ)
                δ(q_o,λ,t) = (q_o,λ,t пробел) при p(t) >= p(o)
                δ(q_o,λ,X) = (q0,oX,λ) при X=E или p(X) < p(o)
                δ(q_a,#,X) = (q_e,X,λ)
                δ(q_e,λ,t) = (q_e,λ,t пробел)
                δ(q_e,λ,E) = (q_f,λ,λ)
                """);
    }
}
