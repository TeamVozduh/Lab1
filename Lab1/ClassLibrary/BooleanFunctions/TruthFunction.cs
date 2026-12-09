using System.Numerics;

namespace ClassLibrary.BooleanFunctions;

public sealed record NormalForm(string Formula, int Literals, int Terms, string TermName);
public sealed record LogicInput(bool IsNumber, string Text);
public sealed record ComparisonResult(bool Equivalent, string? CounterWord, int? CounterIndex,
    bool? LeftValue, bool? RightValue, TruthFunction Left, TruthFunction Right);

/// <summary>Булева функция хранит весь столбец значений; строка t соответствует биту t номера.</summary>
public sealed class TruthFunction
{
    public const int MaxVariables = 10;
    private static readonly string[] Names = ["p", "q", "r", "s", "t", "u", "v", "w", "x", "y"];
    public IReadOnlyList<string> Variables { get; }
    public IReadOnlyList<bool> Values { get; }
    public int RowCount => Values.Count;
    public BigInteger Number { get; }

    private TruthFunction(IEnumerable<string> variables, IEnumerable<bool> values)
    {
        Variables = Array.AsReadOnly(variables.ToArray());
        Values = Array.AsReadOnly(values.ToArray());
        BigInteger number = 0;
        for (int t = 0; t < Values.Count; t++) if (Values[t]) number |= BigInteger.One << t;
        Number = number;
    }
    public static IReadOnlyList<string> DefaultVariables(int n)
    {
        if (n < 1 || n > MaxVariables) throw new LogicException("Число переменных по номеру должно быть от 1 до 10.");
        return Array.AsReadOnly(Names.Take(n).ToArray());
    }
    public static TruthFunction FromNumber(int n, string text)
    {
        var variables = DefaultVariables(n);
        // Ограничиваем длину до разбора: 1024 двоичных разряда помещаются в 309 десятичных цифр.
        if (text is null || text.Trim().Length > 310 ||
            !BigInteger.TryParse(text.Trim(), System.Globalization.NumberStyles.None,
                System.Globalization.CultureInfo.InvariantCulture, out var number))
            throw new LogicException("Номер функции — неотрицательное целое десятичное число (до 310 цифр).");
        int rows = 1 << n;
        if (number < 0 || number >= (BigInteger.One << rows)) throw new LogicException($"Для n={n} номер должен быть меньше 2^{rows}.");
        return new(variables, Enumerable.Range(0, rows).Select(t => ((number >> t) & 1) != 0));
    }
    public static TruthFunction FromFormula(string text) => FromParsed(LogicParser.Parse(text));
    public static TruthFunction FromParsed(ParsedFormula formula, IReadOnlyList<string>? variables = null)
    {
        var names = variables ?? formula.Variables;
        if (names.Count > MaxVariables || names.Distinct(StringComparer.Ordinal).Count() != names.Count)
            throw new LogicException("Нужны различные имена не более 10 переменных.");
        if (formula.Variables.Except(names, StringComparer.Ordinal).Any())
            throw new LogicException("В формуле есть переменная вне общего списка.");
        var values = new bool[1 << names.Count];
        var state = new Dictionary<string, bool>(StringComparer.Ordinal);
        for (int t = 0; t < values.Length; t++)
        {
            for (int i = 0; i < names.Count; i++) state[names[i]] = (t & (1 << (names.Count - i - 1))) != 0;
            values[t] = formula.Evaluate(state);
        }
        return new(names, values);
    }
    public string Word(int t) => Variables.Count == 0 ? "∅" : Convert.ToString(t, 2).PadLeft(Variables.Count, '0');

    /// <summary>Строит совершенную форму по строкам таблицы; константы записывает как 0 и 1.</summary>
    public NormalForm BuildNormalForm(bool dnf)
    {
        bool all = Values.All(x => x), none = Values.All(x => !x);
        if (all || none) return new(all ? "1" : "0", 0, 0, dnf ? "конъюнктов" : "дизъюнктов");
        var terms = new List<string>();
        for (int t = 0; t < Values.Count; t++)
        {
            if (Values[t] != dnf) continue;
            var literals = new List<string>();
            for (int i = 0; i < Variables.Count; i++)
            {
                bool bit = (t & (1 << (Variables.Count - i - 1))) != 0;
                literals.Add((bit == dnf ? "" : "¬") + Variables[i]);
            }
            terms.Add("(" + string.Join(dnf ? " ∧ " : " ∨ ", literals) + ")");
        }
        return new(string.Join(dnf ? " ∨ " : " ∧ ", terms), terms.Count * Variables.Count,
            terms.Count, dnf ? "конъюнктов" : "дизъюнктов");
    }

    /// <summary>Сравнивает на одном пространстве наборов, включая переменные только одной стороны.</summary>
    public static ComparisonResult Compare(LogicInput left, LogicInput right, int numberVariables = 3)
    {
        var a = left.IsNumber ? null : LogicParser.Parse(left.Text);
        var b = right.IsNumber ? null : LogicParser.Parse(right.Text);
        IReadOnlyList<string> names = left.IsNumber || right.IsNumber ? DefaultVariables(numberVariables) :
            Array.AsReadOnly(a!.Variables.Concat(b!.Variables).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray());
        if (names.Count > MaxVariables) throw new LogicException("Общее число переменных превышает 10.");
        if ((a?.Variables ?? []).Concat(b?.Variables ?? []).Except(names, StringComparer.Ordinal).Any())
            throw new LogicException("При сравнении с номером используйте переменные из списка: " + string.Join(", ", names));
        var l = left.IsNumber ? FromNumber(numberVariables, left.Text) : FromParsed(a!, names);
        var r = right.IsNumber ? FromNumber(numberVariables, right.Text) : FromParsed(b!, names);
        for (int t = 0; t < l.RowCount; t++)
            if (l.Values[t] != r.Values[t]) return new(false, l.Word(t), t, l.Values[t], r.Values[t], l, r);
        return new(true, null, null, null, null, l, r);
    }
}
