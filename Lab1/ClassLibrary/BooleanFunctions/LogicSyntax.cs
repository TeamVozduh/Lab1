namespace ClassLibrary.BooleanFunctions;

/// <summary>Ошибка формулы с позицией, отсчитываемой от единицы.</summary>
public sealed class LogicException(string message, int position = 0)
    : ArgumentException(position > 0 ? $"{message} Позиция: {position}." : message)
{
    public int Position { get; } = position;
}

public enum LogicTokenKind { Variable, Constant, Not, And, Or, Xor, Implies, Equivalent, Open, Close }
public sealed record LogicToken(LogicTokenKind Kind, string Text, int Position);

/// <summary>Лексер отделён от парсера. Все формы одного оператора получают общий тип.</summary>
public static class LogicLexer
{
    public static IReadOnlyList<LogicToken> Tokenize(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (text.Length > 4096) throw new LogicException("Формула длиннее 4096 символов.");
        var result = new List<LogicToken>();
        for (int i = 0; i < text.Length;)
        {
            if (char.IsWhiteSpace(text[i])) { i++; continue; }
            int start = i;
            if (char.IsAsciiLetter(text[i]) || text[i] == '_')
            {
                while (i < text.Length && (char.IsAsciiLetterOrDigit(text[i]) || text[i] == '_')) i++;
                string word = text[start..i];
                var kind = word.ToLowerInvariant() switch
                {
                    "not" => LogicTokenKind.Not, "and" => LogicTokenKind.And, "or" => LogicTokenKind.Or,
                    "true" or "false" => LogicTokenKind.Constant, _ => LogicTokenKind.Variable
                };
                result.Add(new(kind, word, start + 1));
            }
            else
            {
                string symbol = text[i++].ToString();
                if (symbol == "-" && i < text.Length && text[i] == '>') { symbol = "->"; i++; }
                else if ((symbol == "&" || symbol == "|") && i < text.Length && text[i].ToString() == symbol) i++;
                var kind = symbol switch
                {
                    "!" or "¬" => LogicTokenKind.Not, "&" or "∧" => LogicTokenKind.And,
                    "|" or "∨" => LogicTokenKind.Or, "^" or "⊕" => LogicTokenKind.Xor,
                    "->" or "→" => LogicTokenKind.Implies, "=" or "≡" => LogicTokenKind.Equivalent,
                    "(" => LogicTokenKind.Open, ")" => LogicTokenKind.Close,
                    "0" or "1" => LogicTokenKind.Constant,
                    _ => throw new LogicException($"Недопустимый символ «{symbol}».", start + 1)
                };
                result.Add(new(kind, symbol, start + 1));
            }
            if (result.Count > 512) throw new LogicException("В формуле больше 512 лексем.");
        }
        if (result.Count == 0) throw new LogicException("Введите формулу.");
        return result.AsReadOnly();
    }
}

/// <summary>Сортировочная станция: переводит инфиксную запись в обратную польскую.</summary>
public static class LogicParser
{
    public static ParsedFormula Parse(string text)
    {
        var tokens = LogicLexer.Tokenize(text);
        var output = new List<LogicToken>();
        var operators = new Stack<LogicToken>();
        bool needOperand = true;
        foreach (var token in tokens)
        {
            switch (token.Kind)
            {
                case LogicTokenKind.Variable or LogicTokenKind.Constant:
                    if (!needOperand) throw new LogicException("Между операндами нужен оператор.", token.Position);
                    output.Add(token); needOperand = false; break;
                case LogicTokenKind.Open:
                    if (!needOperand) throw new LogicException("Перед скобкой нужен оператор.", token.Position);
                    operators.Push(token); break;
                case LogicTokenKind.Close:
                    if (needOperand) throw new LogicException("Перед закрывающей скобкой нужен операнд.", token.Position);
                    while (operators.Count > 0 && operators.Peek().Kind != LogicTokenKind.Open) output.Add(operators.Pop());
                    if (operators.Count == 0) throw new LogicException("Лишняя закрывающая скобка.", token.Position);
                    operators.Pop(); needOperand = false; break;
                case LogicTokenKind.Not:
                    if (!needOperand) throw new LogicException("Отрицание должно стоять перед операндом.", token.Position);
                    operators.Push(token); break;
                default:
                    if (needOperand) throw new LogicException("Перед оператором нужен операнд.", token.Position);
                    // Импликация правоассоциативна: p -> q -> r означает p -> (q -> r).
                    while (operators.Count > 0 && operators.Peek().Kind != LogicTokenKind.Open &&
                        (Priority(operators.Peek().Kind) > Priority(token.Kind) ||
                         (Priority(operators.Peek().Kind) == Priority(token.Kind) && token.Kind != LogicTokenKind.Implies)))
                        output.Add(operators.Pop());
                    operators.Push(token); needOperand = true; break;
            }
        }
        if (needOperand) throw new LogicException("Формула заканчивается без операнда.", text.Length);
        while (operators.Count > 0)
        {
            var token = operators.Pop();
            if (token.Kind == LogicTokenKind.Open) throw new LogicException("Не закрыта скобка.", token.Position);
            output.Add(token);
        }
        return new ParsedFormula(tokens, output);
    }

    private static int Priority(LogicTokenKind kind) => kind switch
    {
        LogicTokenKind.Not => 6, LogicTokenKind.And => 5, LogicTokenKind.Xor => 4,
        LogicTokenKind.Or => 3, LogicTokenKind.Implies => 2, LogicTokenKind.Equivalent => 1, _ => 0
    };
}

/// <summary>Проверенная формула: исходная ОПЗ и её развёртка только в ¬, ∧, ∨.</summary>
public sealed class ParsedFormula
{
    private sealed record Node(LogicTokenKind Kind, string Text, Node? Left = null, Node? Right = null)
    {
        // Считаем развёрнутые вхождения, даже если поддерево используется дважды.
        public long Size { get; } = 1 + (Left?.Size ?? 0) + (Right?.Size ?? 0);
    }
    private readonly IReadOnlyList<LogicToken> basisRpn;
    public IReadOnlyList<LogicToken> Tokens { get; }
    public IReadOnlyList<LogicToken> Rpn { get; }
    public IReadOnlyList<string> Variables { get; }
    public string BasisFormula { get; }
    public string RpnText => string.Join(" ", Rpn.Select(t => Symbol(t.Kind, t.Text)));

    internal ParsedFormula(IReadOnlyList<LogicToken> tokens, List<LogicToken> rpn)
    {
        Tokens = tokens;
        Rpn = rpn.AsReadOnly();
        Variables = Array.AsReadOnly(rpn.Where(t => t.Kind == LogicTokenKind.Variable).Select(t => t.Text)
            .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray());
        if (Variables.Count > TruthFunction.MaxVariables) throw new LogicException("Допустимо не более 10 переменных.");
        var stack = new Stack<Node>();
        foreach (var token in rpn)
        {
            var k = token.Kind;
            if (k is LogicTokenKind.Variable or LogicTokenKind.Constant) stack.Push(new(k, token.Text));
            else if (k == LogicTokenKind.Not) stack.Push(Not(stack.Pop()));
            else
            {
                var b = stack.Pop(); var a = stack.Pop();
                stack.Push(k switch
                {
                    LogicTokenKind.Implies => Or(Not(a), b),
                    LogicTokenKind.Xor => Or(And(a, Not(b)), And(Not(a), b)),
                    LogicTokenKind.Equivalent => Or(And(a, b), And(Not(a), Not(b))),
                    _ => new Node(k, "", a, b)
                });
            }
            if (stack.Peek().Size > 20000) throw new LogicException("Развёртка в базис превышает 20000 узлов. Сократите формулу.");
        }
        var root = stack.Pop();
        BasisFormula = Format(root);
        var basis = new List<LogicToken>();
        Flatten(root, basis);
        basisRpn = basis.AsReadOnly();
    }

    /// <summary>Вычисляет ОПЗ уже после переписывания расширенных операций в базис.</summary>
    public bool Evaluate(IReadOnlyDictionary<string, bool> values)
    {
        var stack = new Stack<bool>();
        foreach (var token in basisRpn)
        {
            switch (token.Kind)
            {
                case LogicTokenKind.Variable:
                    if (!values.TryGetValue(token.Text, out var value)) throw new LogicException($"Нет значения переменной {token.Text}.");
                    stack.Push(value); break;
                case LogicTokenKind.Constant: stack.Push(token.Text == "1" || token.Text.Equals("true", StringComparison.OrdinalIgnoreCase)); break;
                case LogicTokenKind.Not: stack.Push(!stack.Pop()); break;
                default:
                    var b = stack.Pop(); var a = stack.Pop();
                    stack.Push(token.Kind == LogicTokenKind.And ? a && b : a || b); break;
            }
        }
        return stack.Pop();
    }
    private static Node Not(Node a) => new(LogicTokenKind.Not, "", a);
    private static Node And(Node a, Node b) => new(LogicTokenKind.And, "", a, b);
    private static Node Or(Node a, Node b) => new(LogicTokenKind.Or, "", a, b);
    private static string Format(Node n) => n.Kind switch
    {
        LogicTokenKind.Variable or LogicTokenKind.Constant => n.Text,
        LogicTokenKind.Not => $"¬{(n.Left!.Kind is LogicTokenKind.Variable or LogicTokenKind.Constant ? Format(n.Left) : "(" + Format(n.Left) + ")")}",
        _ => $"({Format(n.Left!)} {Symbol(n.Kind, "")} {Format(n.Right!)})"
    };
    private static void Flatten(Node n, List<LogicToken> output)
    {
        if (n.Left is not null) Flatten(n.Left, output);
        if (n.Right is not null) Flatten(n.Right, output);
        output.Add(new(n.Kind, n.Text, 0));
    }
    internal static string Symbol(LogicTokenKind kind, string text) => kind switch
    {
        LogicTokenKind.Not => "¬", LogicTokenKind.And => "∧", LogicTokenKind.Or => "∨",
        LogicTokenKind.Xor => "⊕", LogicTokenKind.Implies => "→", LogicTokenKind.Equivalent => "≡", _ => text
    };
}
