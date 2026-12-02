using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace AlgoCraft.Core.Diagnostics
{
    /// <summary>
    /// Traduction en anglais des messages d'erreur et des conseils (interface en anglais).
    /// Les messages sont écrits en français dans le cœur ; chaque modèle ci-dessous (« {0} » = partie variable : nom, valeur…)
    /// donne sa version anglaise. Les parties variables connues (« la fin de la ligne », « entier », « Alors »…) sont traduites aussi.
    /// Un message sans modèle reste en français : rien n'est perdu.
    /// </summary>
    public static class TraductionMessages
    {
        private static readonly (string fr, string en)[] Phrases =
        {
            ("Apostrophe inattendue.", "Unexpected apostrophe."),
            ("Les textes s'écrivent entre guillemets doubles : \"Bonjour\".", "Texts are written between double quotes: \"Hello\"."),
            ("Commentaire /* jamais fermé.", "Comment /* never closed."),
            ("Ajoutez */ à la fin du commentaire.", "Add */ at the end of the comment."),
            ("Texte jamais fermé : il manque le guillemet final.", "Text never closed: the closing quote is missing."),
            ("Exemple : Ecrire(\"Bonjour\")", "Example: Print(\"Hello\")"),
            ("Nombre mal écrit : « {0} ».", "Badly written number: \"{0}\"."),
            ("Un nom de variable ne peut pas commencer par un chiffre.", "A variable name cannot start with a digit."),
            ("Le nombre {0} est trop grand pour un entier (maximum 2147483647).", "The number {0} is too large for an integer (maximum 2147483647)."),
            ("Écrivez-le avec une partie décimale (ex. 3000000000.0) pour en faire un réel.", "Write it with a decimal part (e.g. 3000000000.0) to make it a real."),
            ("Caractère inattendu « {0} ».", "Unexpected character \"{0}\"."),
            ("« {0} » attendu {1}, mais on trouve {2}.", "\"{0}\" expected {1}, but found {2}."),
            ("Nom attendu {0}, mais on trouve {1}.", "Name expected {0}, but found {1}."),
            ("Fin de ligne attendue après {0}, mais on trouve {1}.", "End of line expected after {0}, but found {1}."),
            ("Une seule instruction par ligne (ou séparez-les par « ; »).", "One instruction per line (or separate them with \";\")."),
            ("Un second « Algorithme » commence ici : un fichier ne peut contenir qu'un seul algorithme.", "A second \"Algorithm\" starts here: a file can only contain one algorithm."),
            ("Placez chaque algorithme dans son propre fichier (ou dans un nouvel onglet).", "Put each algorithm in its own file (or in a new tab)."),
            ("{0} se trouve après la « Fin » de l'algorithme.", "{0} is after the \"End\" of the algorithm."),
            ("Seules des fonctions, procédures ou structures peuvent suivre « Fin ».", "Only functions, procedures or structures can follow \"End\"."),
            ("« = » attendu après le nom de la constante « {0} ».", "\"=\" expected after the name of the constant \"{0}\"."),
            ("« : » attendu après « {0}[…] ».", "\":\" expected after \"{0}[…]\"."),
            ("Une valeur initiale ne peut pas être donnée dans la déclaration.", "An initial value cannot be given in the declaration."),
            ("Déclarez « {0} », puis affectez-le après « Début » : {1}", "Declare \"{0}\", then assign it after \"Begin\": {=1}"),
            ("Taille du tableau manquante.", "Array size missing."),
            ("« de » attendu après « {0}[…] ».", "\"of\" expected after \"{0}[…]\"."),
            ("Type attendu, mais on trouve {0}.", "Type expected, but found {0}."),
            ("Types possibles : entier, reel, chaine, booleen, ou le nom d'une structure.", "Possible types: integer, real, string, boolean, or the name of a structure."),
            ("Un tableau ne peut pas contenir d'autres tableaux.", "An array cannot contain other arrays."),
            ("Utilisez un tableau à plusieurs dimensions : tableau[3, 4] de entier", "Use a multi-dimensional array: array[3, 4] of integer"),
            ("« {0} » n'est pas un type.", "\"{0}\" is not a type."),
            ("Les bornes « début..fin » ne sont pas prises en charge.", "\"start..end\" bounds are not supported."),
            ("Donnez le nombre de cases : tableau[10] de entier (indices de 0 à 9).", "Give the number of cells: array[10] of integer (indices from 0 to 9)."),
            ("« FinStructure » manquant pour la structure « {0} ».", "\"EndStruct\" missing for the structure \"{0}\"."),
            ("Champ attendu dans la structure « {0} », mais on trouve {1}.", "Field expected in the structure \"{0}\", but found {1}."),
            ("Impossible de définir une fonction à l'intérieur de « {0} ».", "A function cannot be defined inside \"{0}\"."),
            ("Impossible de définir une procédure à l'intérieur de « {0} ».", "A procedure cannot be defined inside \"{0}\"."),
            ("Placez-la avant ou après « {0} ».", "Put it before or after \"{0}\"."),
            ("Une procédure ne renvoie pas de valeur : « {0} » ne peut pas avoir de type de retour.", "A procedure returns no value: \"{0}\" cannot have a return type."),
            ("Utilisez « Fonction » si elle doit renvoyer un résultat.", "Use \"Function\" if it must return a result."),
            ("Une fonction ne peut pas renvoyer un tableau.", "A function cannot return an array."),
            ("Passez le tableau en paramètre à une procédure qui le remplit.", "Pass the array as a parameter to a procedure that fills it."),
            ("Type de retour manquant pour la fonction « {0} ».", "Return type missing for the function \"{0}\"."),
            ("« {0} » manquant pour « {1} » (ligne {2}).", "\"{0}\" missing for \"{1}\" (line {2})."),
            ("Chaque « {0} » doit être fermé par « {1} ».", "Each \"{0}\" must be closed by \"{1}\"."),
            ("« {0} » sans « Si » correspondant.", "\"{0}\" without a matching \"If\"."),
            ("« Sinon » ne peut apparaître qu'entre « Si … Alors » et « FinSi ».", "\"Else\" can only appear between \"If … Then\" and \"EndIf\"."),
            ("« {0} » inattendu : le bloc « {1} » ouvert ligne {2} attend « {3} ».", "Unexpected \"{0}\": the \"{1}\" block opened on line {2} expects \"{3}\"."),
            ("« {0} » inattendu.", "Unexpected \"{0}\"."),
            ("Aucun bloc ouvert ne se ferme par « {0} » : il est en trop, ou le début de son bloc manque.", "No open block is closed by \"{0}\": it is extra, or the start of its block is missing."),
            ("Fermez d'abord « {0} » (ligne {1}) avec « {2} ».", "First close \"{0}\" (line {1}) with \"{2}\"."),
            ("« {0} » attendu pour fermer « {1} » (ligne {2}).", "\"{0}\" expected to close \"{1}\" (line {2})."),
            ("Un texte seul n'est pas une instruction.", "A text on its own is not an instruction."),
            ("Pour l'afficher : {0}", "To display it: {=0}"),
            ("Instruction attendue, mais on trouve {0}.", "Instruction expected, but found {0}."),
            ("« Début » inattendu ici.", "Unexpected \"Begin\" here."),
            ("« Début » ne s'écrit qu'une fois, avant les instructions de l'algorithme.", "\"Begin\" is written only once, before the instructions of the algorithm."),
            ("« Alors » inattendu : il doit suivre la condition d'un « Si » sur la même ligne.", "Unexpected \"Then\": it must follow the condition of an \"If\" on the same line."),
            ("On ne peut affecter une valeur qu'à une variable, une case de tableau ou un champ.", "A value can only be assigned to a variable, an array cell or a field."),
            ("Valeur manquante après « <- ».", "Value missing after \"<-\"."),
            ("« = » compare deux valeurs ; pour affecter, utilisez la flèche « <- ».", "\"=\" compares two values; to assign, use the arrow \"<-\"."),
            ("Vouliez-vous dire « {0} » ?", "Did you mean \"{0}\"?"),
            ("Vérifiez l'orthographe de l'instruction.", "Check the spelling of the instruction."),
            ("Instruction « {0} » inconnue.", "Unknown instruction \"{0}\"."),
            ("Instruction incomplète : {0} inattendu après « {1} ».", "Incomplete instruction: unexpected {0} after \"{1}\"."),
            ("Une affectation s'écrit : variable <- valeur", "An assignment is written: variable <- value"),
            ("Un seul « Sinon » par « Si ».", "Only one \"Else\" per \"If\"."),
            ("Condition manquante après « {0} ».", "Condition missing after \"{0}\"."),
            ("Une condition compare des valeurs avec « = », pas avec « <- ».", "A condition compares values with \"=\", not with \"<-\"."),
            ("« Alors » attendu après la condition du « {0} », mais on trouve {1}.", "\"Then\" expected after the condition of the \"{0}\", but found {1}."),
            ("« allant de » attendu après « Pour {0} ».", "\"from\" expected after \"For {0}\"."),
            ("« à » attendu après la valeur de départ de la boucle, mais on trouve {0}.", "\"to\" expected after the start value of the loop, but found {0}."),
            ("Tableau ou texte attendu après « Pour Chaque {0} Dans ».", "Array or text expected after \"For Each {0} In\"."),
            ("« Fois » attendu après le nombre de tours, mais on trouve {0}.", "\"Times\" expected after the number of rounds, but found {0}."),
            ("Exemple : Répéter 5 Fois … FinRépéter (ou « Répéter » seul … « Jusqu'à condition »)", "Example: Repeat 5 Times … EndRepeat (or \"Repeat\" alone … \"Until condition\")"),
            ("Condition manquante après « Tant que ».", "Condition missing after \"While\"."),
            ("Condition manquante après « Jusqu'à ».", "Condition missing after \"Until\"."),
            ("« {0} » doit indiquer la variable à remplir.", "\"{0}\" must name the variable to fill."),
            ("Parenthèse fermante « ) » manquante pour {0}.", "Closing parenthesis \")\" missing for {0}."),
            ("Deux comparaisons à la suite ne sont pas permises.", "Two comparisons in a row are not allowed."),
            ("Écrivez par exemple : (a < b) ET (b < c)", "Write for example: (a < b) AND (b < c)"),
            ("Valeur attendue avant « {0} ».", "Value expected before \"{0}\"."),
            ("Valeur manquante avant « {0} ».", "Value missing before \"{0}\"."),
            ("Expression incomplète : une valeur est attendue avant la fin de la ligne.", "Incomplete expression: a value is expected before the end of the line."),
            ("Valeur attendue, mais on trouve {0}.", "Value expected, but found {0}."),
            ("La structure « {0} » est déjà définie.", "The structure \"{0}\" is already defined."),
            ("Le champ « {0} » apparaît deux fois dans « {1} ».", "The field \"{0}\" appears twice in \"{1}\"."),
            ("Le champ « {0} » doit être de type entier, reel, chaine ou booleen.", "The field \"{0}\" must be of type integer, real, string or boolean."),
            ("Les tableaux et structures imbriqués dans une structure ne sont pas encore pris en charge.", "Arrays and structures nested in a structure are not supported yet."),
            ("« {0} » est déjà déclaré.", "\"{0}\" is already declared."),
            ("« {0} » est défini deux fois.", "\"{0}\" is defined twice."),
            ("Chaque fonction ou procédure doit avoir un nom différent.", "Each function or procedure must have a different name."),
            ("« {0} » est à la fois une variable et une fonction.", "\"{0}\" is both a variable and a function."),
            ("« {0} » est à la fois une variable et une procédure.", "\"{0}\" is both a variable and a procedure."),
            ("Le paramètre « {0} » apparaît deux fois.", "The parameter \"{0}\" appears twice."),
            ("Type « {0} » inconnu.", "Unknown type \"{0}\"."),
            ("Types possibles : entier, reel, chaine, booleen, tableau[…] de …, ou une structure définie avec « Structure ».", "Possible types: integer, real, string, boolean, array[…] of …, or a structure defined with \"Struct\"."),
            ("La variable « {0} » est déclarée deux fois.", "The variable \"{0}\" is declared twice."),
            ("« {0} » est déclaré deux fois dans « {1} ».", "\"{0}\" is declared twice in \"{1}\"."),
            ("La taille du tableau « {0} » doit être un entier.", "The size of the array \"{0}\" must be an integer."),
            ("La taille du tableau « {0} » doit être supérieure à 0.", "The size of the array \"{0}\" must be greater than 0."),
            ("La valeur d'une constante doit être un nombre, un texte, Vrai ou Faux.", "The value of a constant must be a number, a text, True or False."),
            ("Une fonction ne peut pas modifier ses paramètres : « {0} » ne peut pas être « {1} ».", "A function cannot change its parameters: \"{0}\" cannot be \"{1}\" (passed by reference)."),
            ("« {0} » est passé par valeur à « {1} » : la procédure modifie une copie, l'appelant ne verra pas ce changement.", "\"{0}\" is passed by value to \"{1}\": the procedure changes a copy, the caller will not see this change."),
            ("Pour modifier la variable de l'appelant, passez-la par référence : « E/S {0} ».", "To change the caller's variable, pass it by reference: \"E/S {0}\" (or \"InOut {0}\")."),
            ("Passer « {0} » en Entrée/Sortie (E/S)", "Pass \"{0}\" as In/Out (E/S)"),
            ("Utilisez une procédure, ou renvoyez le résultat avec Retourne.", "Use a procedure, or return the result with Return."),
            ("La fonction « {0} » ne renvoie jamais de résultat.", "The function \"{0}\" never returns a result."),
            ("Ajoutez « Retourne … » dans son corps (une procédure, elle, ne renvoie rien).", "Add \"Return …\" in its body (a procedure, on the other hand, returns nothing)."),
            ("On ne peut pas afficher un tableau entier.", "A whole array cannot be displayed."),
            ("Affichez ses cases une par une dans une boucle Pour.", "Display its cells one by one in a For loop."),
            ("On ne peut pas afficher une structure entière.", "A whole structure cannot be displayed."),
            ("Affichez ses champs : p.x, p.y…", "Display its fields: p.x, p.y…"),
            ("Cette procédure ne renvoie pas de valeur à afficher.", "This procedure returns no value to display."),
            ("On ne peut pas lire un tableau entier.", "A whole array cannot be read."),
            ("Lisez ses cases une par une : Lire(t[i]) dans une boucle Pour.", "Read its cells one by one: Read(t[i]) in a For loop."),
            ("On ne peut pas lire une structure entière.", "A whole structure cannot be read."),
            ("Lisez ses champs : Lire(p.x)", "Read its fields: Read(p.x)"),
            ("« Retourne » n'est permis que dans une fonction ou une procédure.", "\"Return\" is only allowed in a function or a procedure."),
            ("« Retourne » doit donner le résultat de la fonction « {0} ».", "\"Return\" must give the result of the function \"{0}\"."),
            ("Une procédure ne renvoie pas de valeur : « {0} » ne peut pas utiliser « Retourne {1} ».", "A procedure returns no value: \"{0}\" cannot use \"Return {1}\"."),
            ("Transformez-la en fonction, ou écrivez simplement « Retourne » pour en sortir.", "Turn it into a function, or simply write \"Return\" to leave it."),
            ("Le résultat de la fonction « {0} » n'est pas utilisé.", "The result of the function \"{0}\" is not used."),
            ("« {0} » calcule une valeur : utilisez-la dans une expression.", "\"{0}\" computes a value: use it in an expression."),
            ("Le compteur « {0} » n'est pas déclaré : il est considéré comme un entier.", "The counter \"{0}\" is not declared: it is treated as an integer."),
            ("Ajoutez « {0} » dans la section Variables.", "Add \"{=0}\" in the Variables section."),
            ("« {0} » est une constante : elle ne peut pas servir de compteur.", "\"{0}\" is a constant: it cannot be used as a counter."),
            ("Le compteur « {0} » doit être de type entier (il est de type {1}).", "The counter \"{0}\" must be of type integer (it is of type {1})."),
            ("La valeur de départ de la boucle Pour doit être un nombre (ici : {0}).", "The start value of the For loop must be a number (here: {0})."),
            ("La valeur d'arrivée de la boucle Pour doit être un nombre (ici : {0}).", "The end value of the For loop must be a number (here: {0})."),
            ("Le pas de la boucle Pour doit être un nombre (ici : {0}).", "The step of the For loop must be a number (here: {0})."),
            ("La valeur de départ de la boucle est un réel, alors que le compteur « {0} » est un entier.", "The start value of the loop is a real, while the counter \"{0}\" is an integer."),
            ("La valeur d'arrivée de la boucle est un réel, alors que le compteur « {0} » est un entier.", "The end value of the loop is a real, while the counter \"{0}\" is an integer."),
            ("Le pas de la boucle est un réel, alors que le compteur « {0} » est un entier.", "The step of the loop is a real, while the counter \"{0}\" is an integer."),
            ("Le pas d'une boucle Pour ne peut pas valoir 0.", "The step of a For loop cannot be 0."),
            ("Sans « pas », la boucle « Pour {0} » compte vers le haut : si elle doit compter à rebours, ajoutez « pas -1 ».", "Without \"step\", the loop \"For {0}\" counts up: if it must count down, add \"step -1\"."),
            ("Ajouter « pas -1 » (compter à rebours)", "Add \"step -1\" (count down)"),
            ("« Sortir » doit se trouver à l'intérieur d'une boucle (Pour, Pour Chaque, TantQue, Répéter).", "\"Break\" must be inside a loop (For, For Each, While, Repeat)."),
            ("« Continuer » doit se trouver à l'intérieur d'une boucle (Pour, Pour Chaque, TantQue, Répéter).", "\"Continue\" must be inside a loop (For, For Each, While, Repeat)."),
            ("« Continuer » passe directement au tour suivant de la boucle qui l'entoure.", "\"Continue\" goes straight to the next round of the surrounding loop."),
            ("« Sortir » arrête la boucle qui l'entoure ; pour quitter une fonction, utilisez « Retourne ».", "\"Break\" stops the surrounding loop; to leave a function, use \"Return\"."),
            ("Le nombre de tours de « Répéter … Fois » doit être un entier (ici : {0}).", "The number of rounds of \"Repeat … Times\" must be an integer (here: {0})."),
            ("Convertissez-le avec Ent(…) ou Arrondi(…).", "Convert it with Floor(…) or Round(…)."),
            ("« Pour Chaque » parcourt un tableau à une seule dimension, or « {0} » en a {1}.", "\"For Each\" goes through a one-dimensional array, but \"{0}\" has {1}."),
            ("Pour un tableau à plusieurs dimensions, utilisez des boucles Pour imbriquées (une par dimension).", "For a multi-dimensional array, use nested For loops (one per dimension)."),
            ("« Pour Chaque » parcourt un tableau ou un texte, or « {0} » est de type {1}.", "\"For Each\" goes through an array or a text, but \"{0}\" is of type {1}."),
            ("La variable « {0} » n'est pas déclarée : elle est considérée comme {1}.", "The variable \"{0}\" is not declared: it is treated as {1}."),
            ("« Pour Chaque » ne peut pas connaître la taille de « {0} », reçu en paramètre.", "\"For Each\" cannot know the size of \"{0}\", received as a parameter."),
            ("« Longueur » ne peut pas connaître la taille de « {0} », reçu en paramètre.", "\"Length\" cannot know the size of \"{0}\", received as a parameter."),
            ("Ajoutez un paramètre pour sa taille, ex. Fonction Somme(t : tableau de entier, n : entier) : entier, puis Pour i de 0 à n - 1.", "Add a parameter for its size, e.g. Function Sum(t : array of integer, n : integer) : integer, then For i from 0 to n - 1."),
            ("La condition du « {0} » doit être vraie ou fausse, or « {1} » est de type {2}.", "The condition of the \"{0}\" must be true or false, but \"{1}\" is of type {2}."),
            ("Cette procédure ne renvoie pas de valeur.", "This procedure returns no value."),
            ("On ne peut pas copier un tableau entier d'un coup.", "A whole array cannot be copied at once."),
            ("Copiez-le case par case dans une boucle Pour.", "Copy it cell by cell in a For loop."),
            ("Pour convertir un texte en nombre : EnEntier(texte) ou EnReel(texte).", "To convert a text into a number: ToInt(text) or ToFloat(text)."),
            ("Types incompatibles : {0} est de type {1}, mais la valeur est de type {2}.", "Incompatible types: {0} is of type {1}, but the value is of type {2}."),
            ("« {0} » est une fonction : ajoutez des parenthèses, ex. {1}.", "\"{0}\" is a function: add parentheses, e.g. {1}."),
            ("« {0} » est une procédure : ajoutez des parenthèses, ex. {1}.", "\"{0}\" is a procedure: add parentheses, e.g. {1}."),
            ("Variable « {0} » non déclarée.", "Variable \"{0}\" is not declared."),
            ("Déclarez-la dans la section Variables, ex. {0}", "Declare it in the Variables section, e.g. {=0}"),
            ("Impossible de affecter une valeur à « {0} » : c'est une constante.", "Cannot assign a value to \"{0}\": it is a constant."),
            ("Impossible de lire « {0} » : c'est une constante.", "Cannot read into \"{0}\": it is a constant."),
            ("Impossible de {0} « {1} » : c'est une constante.", "Cannot {0} \"{1}\": it is a constant."),
            ("On ne peut pas modifier un caractère d'un texte directement.", "A character of a text cannot be changed directly."),
            ("Reconstruisez le texte avec SousChaine et « + ».", "Rebuild the text with Substring and \"+\"."),
            ("Un indice de tableau doit être un entier (ici : {0}).", "An array index must be an integer (here: {0})."),
            ("Utilisez Ent(x) pour obtenir la partie entière.", "Use Floor(x) to get the integer part."),
            ("Un texte ne s'indexe qu'avec un seul indice : texte[i].", "A text is indexed with a single index: text[i]."),
            ("« {0} » n'est pas un tableau : on ne peut pas utiliser de crochets.", "\"{0}\" is not an array: brackets cannot be used."),
            ("« {0} » a {1} dimension(s) : il faut {2} indice(s), pas {3}.", "\"{0}\" has {1} dimension(s): {2} index(es) are needed, not {3}."),
            ("« {0} » n'est pas une structure : « .{1} » est impossible.", "\"{0}\" is not a structure: \".{1}\" is impossible."),
            ("La structure « {0} » n'a pas de champ « {1} ».", "The structure \"{0}\" has no field \"{1}\"."),
            ("Champs disponibles : {0}.", "Available fields: {0}."),
            ("Le signe « - » s'applique à un nombre, pas à un {0}.", "The \"-\" sign applies to a number, not to {0}."),
            ("« NON » s'applique à une condition (vrai/faux), pas à un {0}.", "\"NOT\" applies to a condition (true/false), not to {0}."),
            ("« div » (division entière) s'applique à deux entiers.", "\"div\" (integer division) applies to two integers."),
            ("Pour une division décimale, utilisez « / ».", "For a decimal division, use \"/\"."),
            ("« {0} » relie deux conditions (vrai/faux), mais ici on a {1} et {2}.", "\"{0}\" links two conditions (true/false), but here we have {1} and {2}."),
            ("Opération « {0} » impossible entre un {1} et un {2}.", "Operation \"{0}\" is impossible between {1} and {2}."),
            ("« {0} » est une procédure : elle ne renvoie pas de valeur.", "\"{0}\" is a procedure: it returns no value."),
            ("Appelez-la seule sur une ligne, ou transformez-la en fonction.", "Call it alone on a line, or turn it into a function."),
            ("« {0} » attend {1} argument(s), mais {2} sont donnés.", "\"{0}\" expects {1} argument(s), but {2} are given."),
            ("Paramètres : aucun", "Parameters: none"),
            ("Paramètres : {0}", "Parameters: {=0}"),
            ("Le paramètre « {0} » de « {1} » attend un {2}, mais reçoit un {3}.", "The parameter \"{0}\" of \"{1}\" expects {2}, but receives {3}."),
            ("« {0} » modifie son paramètre « {1} » : il faut lui passer une variable, pas « {2} ».", "\"{0}\" changes its parameter \"{1}\": it must be given a variable, not \"{2}\"."),
            ("Rangez d'abord la valeur dans une variable.", "Store the value in a variable first."),
            ("« {0} » modifie son paramètre « {1} » : on ne peut pas lui passer la constante « {2} ».", "\"{0}\" changes its parameter \"{1}\": the constant \"{2}\" cannot be passed to it."),
            ("« {0} » modifie son paramètre « {1} » de type {2} : la variable passée doit être du même type (ici : {3}).", "\"{0}\" changes its parameter \"{1}\" of type {2}: the variable passed must be of the same type (here: {3})."),
            ("Fonction ou procédure « {0} » inconnue.", "Unknown function or procedure \"{0}\"."),
            ("Vérifiez son nom, ou définissez-la avec « Fonction » ou « Procédure ».", "Check its name, or define it with \"Function\" or \"Procedure\"."),
            ("L'argument {0} de « {1} » doit être {2} (ici : {3}).", "Argument {0} of \"{1}\" must be {2} (here: {3})."),
            ("Racine d'un nombre négatif ({0}).", "Square root of a negative number ({0})."),
            ("Dépassement de capacité : le résultat ({0}) dépasse les limites d'un entier (±2 147 483 647).", "Overflow: the result ({0}) is beyond the limits of an integer (±2 147 483 647)."),
            ("Dépassement de capacité.", "Overflow."),
            ("Logarithme d'un nombre négatif ou nul.", "Logarithm of a negative or zero number."),
            ("Modulo par zéro.", "Modulo by zero."),
            ("Alea(n) demande n > 0.", "Random(n) requires n > 0."),
            ("AleaEntre(a, b) demande a ≤ b.", "RandomBetween(a, b) requires a ≤ b."),
            ("SousChaine : à partir de {0} sur {1} caractères, on sort du texte (longueur {2}).", "Substring: from {0} over {1} characters goes beyond the text (length {2})."),
            ("Les positions commencent à 0.", "Positions start at 0."),
            ("« {0} » ne peut pas être converti en entier.", "\"{0}\" cannot be converted to an integer."),
            ("« {0} » ne peut pas être converti en réel.", "\"{0}\" cannot be converted to a real."),
            ("Un booléen ne peut pas être converti en réel.", "A boolean cannot be converted to a real."),
            ("Remplacer : le texte à remplacer est vide.", "Replace: the text to replace is empty."),
            ("Exemple : Remplacer(phrase, \"a\", \"e\")", "Example: Replace(sentence, \"a\", \"e\")"),
            ("CodeCar : le texte est vide, il n'a pas de premier caractère.", "Ord: the text is empty, it has no first character."),
            ("Car({0}) : le code doit être compris entre 1 et 65535.", "Chr({0}): the code must be between 1 and 65535."),
            ("Exemple : Car(65) donne \"A\".", "Example: Chr(65) gives \"A\"."),
            ("« {0} » est une instruction : elle ne renvoie pas de valeur.", "\"{0}\" is an instruction: it does not return a value."),
            ("Écrivez « {0}(…) » seul sur une ligne.", "Write \"{0}(…)\" alone on a line."),
            ("« {0} » attend un tableau, ou un tableau suivi des indices de début et de fin (ici : {1} argument(s)).", "\"{0}\" expects an array, or an array followed by the start and end indices (here: {1} argument(s))."),
            ("Exemple : {0}(notes) ou {0}(notes, 0, 4)", "Example: {0}(marks) or {0}(marks, 0, 4)"),
            ("Le premier argument de « {0} » doit être un tableau de nombres à une dimension (ici : {1}).", "The first argument of \"{0}\" must be a one-dimensional array of numbers (here: {1})."),
            ("L'argument {0} de « {1} » est un indice : il doit être un entier (ici : {2}).", "Argument {0} of \"{1}\" is an index: it must be an integer (here: {2})."),
            ("{0}({1}) : x doit être compris entre -1 et 1.", "{0}({1}): x must be between -1 and 1."),
            ("Ppcm : le résultat ne tient pas dans un entier.", "Lcm: the result does not fit in an integer."),
            ("Factorielle({0}) : n doit être compris entre 0 et 170.", "Factorial({0}): n must be between 0 and 170."),
            ("LoiBinomiale(n, p, k) : la probabilité p doit être comprise entre 0 et 1.", "BinomialPdf(n, p, k): the probability p must be between 0 and 1."),
            ("LoiBinomiale(n, p, k) : n doit être positif.", "BinomialPdf(n, p, k): n must be positive."),
            ("LoiNormale(espérance, écart-type, x) : l'écart-type doit être strictement positif.", "NormalCdf(mean, standard deviation, x): the standard deviation must be strictly positive."),
            ("InverseLoiNormaleCR(p) : p doit être strictement compris entre 0 et 1.", "InvStdNormal(p): p must be strictly between 0 and 1."),
            ("InverseLoiNormale(espérance, écart-type, p) : l'écart-type doit être strictement positif.", "InvNormal(mean, standard deviation, p): the standard deviation must be strictly positive."),
            ("InverseLoiNormale(espérance, écart-type, p) : p doit être strictement compris entre 0 et 1.", "InvNormal(mean, standard deviation, p): p must be strictly between 0 and 1."),
            ("« {0} » attend un tableau.", "\"{0}\" expects an array."),
            ("{0} : les cases {1} à {2} ne sont pas dans le tableau « {3} » (cases 0 à {4}).", "{0}: cells {1} to {2} are not in the array \"{3}\" (cells 0 to {4})."),
            ("L'indice de début doit être inférieur ou égal à l'indice de fin.", "The start index must be less than or equal to the end index."),
            ("Les cases d'un tableau sont numérotées à partir de 0.", "The cells of an array are numbered from 0."),
            ("Somme : le résultat ne tient pas dans un entier.", "Sum: the result does not fit in an integer."),
            ("Convertir en entier : EnEntier(…)", "Convert to integer: ToInt(…)"),
            ("Convertir en réel : EnReel(…)", "Convert to real: ToFloat(…)"),
            ("Comparer à 0 : (…) <> 0", "Compare with 0: (…) <> 0"),
            ("Afficher le résultat : Ecrire(…)", "Display the result: Print(…)"),
            ("Supprimer la ligne {0}", "Delete line {0}"),
            ("Écrire seulement « Retourne » (sortir de la procédure)", "Write only \"Return\" (leave the procedure)"),
            ("Supprimer « {0} » (ligne {1})", "Delete \"{0}\" (line {1})"),
            ("Ajouter « Retourne {0} » à la fin de « {1} » (à adapter)", "Add \"Return {=0}\" at the end of \"{1}\" (adjust it)"),
            ("Fonction « {0} » non prise en charge.", "Function \"{0}\" is not supported."),
            ("La valeur {0} ne tient pas dans un entier.", "The value {0} does not fit in an integer."),
            ("{0} ne tient pas dans un entier.", "{0} does not fit in an integer."),
            ("Utilisez une variable de type reel.", "Use a variable of type real."),
            ("Instruction non prise en charge par l'interpréteur.", "Instruction not supported by the interpreter."),
            ("Le pas de la boucle Pour vaut 0 : la boucle ne s'arrêterait jamais.", "The step of the For loop is 0: the loop would never stop."),
            ("Boucle arrêtée après {0} secondes de calcul : elle ne se termine probablement jamais.", "Loop stopped after {0} seconds of computation: it probably never ends."),
            ("Vérifiez que la condition finit par changer (variable modifiée dans la boucle).", "Check that the condition eventually changes (variable modified in the loop)."),
            ("Une condition doit valoir Vrai ou Faux, pas {0}.", "A condition must be True or False, not {0}."),
            ("Lecture annulée par l'utilisateur.", "Input cancelled by the user."),
            ("Saisie invalide pour « {0} » : {1}.", "Invalid input for \"{0}\": {1}."),
            ("nombre trop grand pour un entier", "number too large for an integer"),
            ("« {0} » n'est pas un nombre entier (ex. 12)", "\"{0}\" is not a whole number (e.g. 12)"),
            ("« {0} » n'est pas un nombre (ex. 3.5)", "\"{0}\" is not a number (e.g. 3.5)"),
            ("Vrai ou Faux est attendu", "True or False is expected"),
            ("Le tableau « {0} » n'a pas de taille.", "The array \"{0}\" has no size."),
            ("Le tableau « {0} » aurait une taille de {1} au moment de sa première utilisation.", "The array \"{0}\" would have a size of {1} when first used."),
            ("Donnez d'abord une valeur à {0} (par exemple avec Lire) avant d'utiliser « {1} ».", "First give a value to {0} (for example with Read) before using \"{1}\"."),
            ("Tableau attendu.", "Array expected."),
            ("« {0} » n'est pas une structure.", "\"{0}\" is not a structure."),
            ("Cible d'affectation invalide.", "Invalid assignment target."),
            ("Impossible de mettre {0} dans un emplacement de type {1}.", "Cannot put {0} into a location of type {1}."),
            ("Trop d'appels imbriqués de « {0} » : récursivité sans condition d'arrêt ?", "Too many nested calls of \"{0}\": recursion without a stopping condition?"),
            ("Vérifiez qu'un cas de base (Si …) arrête les appels récursifs.", "Check that a base case (If …) stops the recursive calls."),
            ("La fonction « {0} » s'est terminée sans « Retourne ».", "The function \"{0}\" ended without \"Return\"."),
            ("Chaque chemin de la fonction doit se terminer par « Retourne valeur ».", "Every path of the function must end with \"Return value\"."),
            ("Indice {0} hors du texte (longueur {1}, indices de 0 à {2}).", "Index {0} is outside the text (length {1}, indices from 0 to {2})."),
            ("Expression non prise en charge.", "Expression not supported."),
            ("Division par zéro.", "Division by zero."),
            ("Au moment du calcul, « {0} » vaut 0.", "At the time of the computation, \"{0}\" is 0."),
            ("Division entière par zéro.", "Integer division by zero."),
            ("Reste d'une division par zéro (mod 0).", "Remainder of a division by zero (mod 0)."),
            ("Opérateur « {0} » non pris en charge.", "Operator \"{0}\" is not supported."),
            ("Pour de très grands nombres, utilisez le type reel.", "For very large numbers, use the real type."),
            ("Un nombre est attendu, pas {0}.", "A number is expected, not {0}."),
            ("Indice de tableau non entier : {0}.", "Non-integer array index: {0}."),
            ("Le tableau « {0} » est trop grand ({1} cases).", "The array \"{0}\" is too large ({1} cells)."),
            ("Indice {0} hors limites pour « {1} » (dimension {2}) : les indices vont de 0 à {3}.", "Index {0} out of bounds for \"{1}\" (dimension {2}): indices go from 0 to {3}."),
            ("Indice {0} hors limites pour « {1} » : les indices vont de 0 à {2}.", "Index {0} out of bounds for \"{1}\": indices go from 0 to {2}."),
            ("Les indices commencent à 0 : un tableau de N cases va de 0 à N-1.", "Indices start at 0: an array of N cells goes from 0 to N-1."),
            ("Remplacer « {0} » par « {1} »", "Replace \"{0}\" with \"{1}\""),
            ("Ajouter « {0} » avant la ligne {1}", "Add \"{0}\" before line {1}"),
            ("Ajouter « {0} » à la fin", "Add \"{0}\" at the end"),
            ("Ajouter « {0} » en fin de ligne", "Add \"{0}\" at the end of the line"),
            ("Déclarer « {0} » dans Variables", "Declare \"{=0}\" in Variables"),
            ("Fermer « {0} » : ajouter « {1} » avant la ligne {2}", "Close \"{0}\": add \"{1}\" before line {2}"),
            ("Supprimer la ligne {0} (« {1} » en trop)", "Delete line {0} (extra \"{1}\")"),
            ("Afficher ce texte avec Ecrire(…)", "Display this text with Print(…)"),
            ("Exemple : {0}", "Example: {=0}"),
            ("Écrivez par exemple : {0}", "Write for example: {=0}"),
        };

        private static readonly (string fr, string en)[] Fragments =
        {
            ("la fin de la ligne", "the end of the line"),
            ("la fin du fichier", "the end of the file"),
            ("le texte \"{0}\"", "the text \"{0}\""),
            ("le nombre {0}", "the number {0}"),
            ("la valeur {0}", "the value {0}"),
            ("pour la constante", "for the constant"),
            ("pour le tableau", "for the array"),
            ("dans la déclaration", "in the declaration"),
            ("après la virgule", "after the comma"),
            ("pour la taille du tableau", "for the array size"),
            ("à la fin des dimensions", "at the end of the dimensions"),
            ("après la taille du tableau", "after the array size"),
            ("après « Structure »", "after \"Struct\""),
            ("après « Fonction »", "after \"Function\""),
            ("après « Procédure »", "after \"Procedure\""),
            ("à la fin des paramètres", "at the end of the parameters"),
            ("pour le paramètre", "for the parameter"),
            ("après « Pour »", "after \"For\""),
            ("après « Pour Chaque »", "after \"For Each\""),
            ("pour fermer l'indice", "to close the index"),
            ("pour fermer la parenthèse", "to close the parenthesis"),
            ("à la fin des arguments de « {0} »", "at the end of the arguments of \"{0}\""),
            ("après « {0} »", "after \"{0}\""),
            ("l'affectation", "the assignment"),
            ("l'appel de « {0} »", "the call of \"{0}\""),
            ("la déclaration de « {0} »", "the declaration of \"{0}\""),
            ("la constante « {0} »", "the constant \"{0}\""),
            ("l'en-tête de « {0} »", "the header of \"{0}\""),
            ("la fin de « {0} »", "the end of \"{0}\""),
            ("l'en-tête de la boucle « Pour »", "the header of the \"For\" loop"),
            ("l'en-tête de la boucle « Pour Chaque »", "the header of the \"For Each\" loop"),
            ("la condition du « TantQue »", "the condition of the \"While\""),
            ("la condition du « Jusqu'à »", "the condition of the \"Until\""),
            ("le résultat de « {0} »", "the result of \"{0}\""),
            ("le paramètre « {0} » de « {1} »", "the parameter \"{0}\" of \"{1}\""),
            ("affecter une valeur à", "assign a value to"),
            ("lire", "read into"),
            ("un entier", "an integer"),
            ("un réel", "a real"),
            ("une chaîne", "a string"),
            ("un booléen", "a boolean"),
            ("de type {0}", "of type {0}"),
            ("un nombre", "a number"),
            ("un texte", "a text"),
            ("une valeur simple", "a simple value"),
            ("au moins {0}", "at least {0}"),
            ("{0} ou {1}", "{0} or {1}"),
            ("entier", "integer"),
            ("reel", "real"),
            ("chaine", "string"),
            ("booleen", "boolean"),
            ("rien", "nothing"),
            ("tableau de {0}", "array of {0}"),
            ("tableau 2D de {0}", "2D array of {0}"),
            ("tableau 3D de {0}", "3D array of {0}"),
            ("Vrai", "True"),
            ("Faux", "False"),
        };

        /// <summary>Mots-clés et fonctions cités entre guillemets : nom anglais.</summary>
        private static readonly Dictionary<string, string> MotsCles = new Dictionary<string, string>
        {
            ["Début"] = "Begin",
            ["Debut"] = "Begin",
            ["Fin"] = "End",
            ["Si"] = "If",
            ["Alors"] = "Then",
            ["Sinon"] = "Else",
            ["SinonSi"] = "ElseIf",
            ["FinSi"] = "EndIf",
            ["Pour"] = "For",
            ["FinPour"] = "EndFor",
            ["TantQue"] = "While",
            ["Tant que"] = "While",
            ["FinTantQue"] = "EndWhile",
            ["Repeter"] = "Repeat",
            ["Répéter"] = "Repeat",
            ["Jusqu'à"] = "Until",
            ["Jusqua"] = "Until",
            ["Fonction"] = "Function",
            ["FinFonction"] = "EndFunction",
            ["Procedure"] = "Procedure",
            ["Procédure"] = "Procedure",
            ["FinProcedure"] = "EndProcedure",
            ["Structure"] = "Struct",
            ["FinStructure"] = "EndStruct",
            ["Retourne"] = "Return",
            ["Ecrire"] = "Print",
            ["Lire"] = "Read",
            ["Faire"] = "Do",
            ["Variables"] = "Variables",
            ["Constantes"] = "Constants",
            ["FinRepeter"] = "EndRepeat",
            ["FinRépéter"] = "EndRepeat",
            ["Répéter … Fois"] = "Repeat … Times",
            ["Pour Chaque"] = "For Each",
            ["Sortir"] = "Break",
            ["Continuer"] = "Continue",
            ["Chaque"] = "Each",
            ["Fois"] = "Times",
            ["de"] = "of",
            ["allant de"] = "from",
            ["à"] = "to",
            ["pas"] = "step",
            ["Dans"] = "In",
            ["ET"] = "AND",
            ["OU"] = "OR",
            ["NON"] = "NOT",
            ["Afficher"] = "Print",
            ["Saisir"] = "Read",
            ["Racine"] = "Sqrt",
            ["Absolu"] = "Abs",
            ["Puissance"] = "Pow",
            ["Maximum"] = "Max",
            ["Minimum"] = "Min",
            ["Arrondi"] = "Round",
            ["Ent"] = "Floor",
            ["Logarithme"] = "Log",
            ["Exponentielle"] = "Exp",
            ["Alea"] = "Random",
            ["AleaEntre"] = "RandomBetween",
            ["Longueur"] = "Length",
            ["Majuscule"] = "Upper",
            ["Minuscule"] = "Lower",
            ["SousChaine"] = "Substring",
            ["EnEntier"] = "ToInt",
            ["EnReel"] = "ToFloat",
            ["EnChaine"] = "ToString",
            ["Plafond"] = "Ceil",
            ["Signe"] = "Sign",
            ["Pgcd"] = "Gcd",
            ["Ppcm"] = "Lcm",
            ["EstPremier"] = "IsPrime",
            ["Factorielle"] = "Factorial",
            ["CoeffBinomial"] = "Binomial",
            ["LoiBinomiale"] = "BinomialPdf",
            ["LoiNormaleCR"] = "StdNormalCdf",
            ["LoiNormale"] = "NormalCdf",
            ["InverseLoiNormaleCR"] = "InvStdNormal",
            ["InverseLoiNormale"] = "InvNormal",
            ["Somme"] = "Sum",
            ["Moyenne"] = "Mean",
            ["EcartType"] = "StdDev",
            ["Mediane"] = "Median",
            ["MinTableau"] = "ArrayMin",
            ["MaxTableau"] = "ArrayMax",
            ["PosMin"] = "ArgMin",
            ["PosMax"] = "ArgMax",
            ["TracerPoint"] = "DrawPoint",
            ["TracerSegment"] = "DrawSegment",
            ["EffacerDessin"] = "ClearDrawing",
            ["EstPair"] = "IsEven",
            ["EstImpair"] = "IsOdd",
            ["Position"] = "IndexOf",
            ["Contient"] = "Contains",
            ["Remplacer"] = "Replace",
            ["Inverser"] = "Reverse",
            ["SansEspaces"] = "Trim",
            ["CodeCar"] = "Ord",
            ["Car"] = "Chr",
        };

        private sealed class Regle
        {
            public Regex Motif;
            public string Anglais;
        }

        // Trou d'abord : les champs statiques sont initialisés dans l'ordre d'écriture
        private static readonly Regex Trou = new Regex(@"\{(\d)\}", RegexOptions.Compiled);
        private static readonly List<Regle> _phrases = Compiler(Phrases, ancre: false);
        private static readonly List<Regle> _fragments = Compiler(Fragments, ancre: true);

        /// <summary>Modèle « … {0} … » → expression régulière (les plus longs d'abord : un modèle court peut faire partie d'un plus long).</summary>
        private static List<Regle> Compiler((string fr, string en)[] modeles, bool ancre)
        {
            var res = new List<Regle>();
            foreach (var (fr, en) in modeles.OrderByDescending(m => Trou.Replace(m.fr, "").Length))
            {
                var parts = Trou.Split(fr);   // texte, numéro, texte, numéro…
                var motif = new System.Text.StringBuilder(ancre ? "^" : "");
                for (int i = 0; i < parts.Length; i++)
                {
                    if (i % 2 == 0) { motif.Append(Regex.Escape(parts[i])); continue; }
                    bool dernier = i == parts.Length - 2 && parts[parts.Length - 1].Length == 0;
                    motif.Append(dernier && !ancre ? $"(?<t{parts[i]}>.+)$" : $"(?<t{parts[i]}>.+?)");
                }
                if (ancre) motif.Append('$');
                res.Add(new Regle { Motif = new Regex(motif.ToString(), RegexOptions.Compiled | RegexOptions.Singleline), Anglais = en });
            }
            return res;
        }

        /// <summary>Trous de la version anglaise : « {0} » (partie traduite si connue) ou « {=0} » (morceau de code : mots-clés traduits).</summary>
        private static readonly Regex TrouAnglais = new Regex(@"\{(=?)(\d)\}", RegexOptions.Compiled);

        private static string Remplir(Regle r, Match m, int profondeur) =>
            TrouAnglais.Replace(r.Anglais, t =>
            {
                string valeur = m.Groups["t" + t.Groups[2].Value].Value;
                return t.Groups[1].Value == "=" ? Code(valeur) : Partie(valeur, profondeur + 1);
            });

        /// <summary>Exemple de code cité dans un conseil : ses mots-clés passent en anglais (Pour → For, entier → integer…).</summary>
        private static string Code(string code)
        {
            try { return Lexique.TraducteurMotsCles.VersAnglais(code); }
            catch (Exception) { return code; }
        }

        /// <summary>Partie variable : mot-clé, fragment connu, ou texte laissé tel quel (nom de variable, valeur…).</summary>
        private static string Partie(string texte, int profondeur)
        {
            if (profondeur > 4 || string.IsNullOrEmpty(texte)) return texte;
            if (MotsCles.TryGetValue(texte, out var mc)) return mc;
            foreach (var r in _fragments)
            {
                var m = r.Motif.Match(texte);
                if (m.Success) return Remplir(r, m, profondeur);
            }
            // Liste « a, b, c » : chaque élément
            if (texte.Contains(", ")) return string.Join(", ", texte.Split(new[] { ", " }, StringSplitOptions.None).Select(x => Partie(x, profondeur + 1)));
            return texte;
        }

        /// <summary>Un mot ou un court fragment seul : nom de type (« entier » → « integer », « tableau de reel » → « array of real »), mot-clé…</summary>
        public static string Fragment(string francais) => Partie(francais, 0);

        /// <summary>Version anglaise d'un message (ou d'un conseil) écrit en français par le cœur.</summary>
        public static string VersAnglais(string francais)
        {
            if (string.IsNullOrEmpty(francais)) return francais;
            // Conseil qui reprend la description d'une fonction intégrée : sa description anglaise
            foreach (var f in Semantique.FonctionsIntegrees.Toutes)
                if (f.Description == francais) return f.DescriptionEn;
            string s = francais;
            foreach (var r in _phrases)
                s = r.Motif.Replace(s, m => Remplir(r, m, 0));
            // Guillemets français restants → guillemets anglais
            s = s.Replace("« ", "\"").Replace(" »", "\"");
            return s;
        }
    }
}
