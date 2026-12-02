Algorithme Fibonacci

Fonction Fib(n : entier) : entier
Debut
    Si n < 2 Alors
        Retourne n
    FinSi
    Retourne Fib(n - 1) + Fib(n - 2)
Fin

Variables
    i, a, b, c : entier
Debut
    a <- 0
    b <- 1
    Pour i de 1 à 10
        c <- a + b
        a <- b
        b <- c
    FinPour
    Ecrire("Itératif : F(11) = ", b)
    Ecrire("Récursif : F(20) = ", Fib(20))
Fin
