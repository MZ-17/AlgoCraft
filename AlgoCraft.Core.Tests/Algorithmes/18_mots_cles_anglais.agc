Algorithm English
Variables
    n, i, total : integer
    ok : boolean
Begin
    Read(n)
    total <- 0
    For i from 1 to n Do
        If i mod 2 = 0 Then
            total <- total + i
        Else
            total <- total - 1
        EndIf
    EndFor
    ok <- total > 0 AND NOT (n = 0)
    While n > 0 Do
        n <- n - 3
    EndWhile
    Print("total = ", total, ", n = ", n, ", ok = ", ok)
End
