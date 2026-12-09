using System.ComponentModel;
using System.Data;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using ClassLibrary.BooleanFunctions;

namespace Lab1.BooleanFunctions;

/// <summary>Команда WPF: разрешение выполнения пересчитывается после изменения результата.</summary>
public sealed class BooleanCommand(Action action, Func<bool>? allowed = null) : ICommand
{
    public bool CanExecute(object? parameter) => allowed?.Invoke() ?? true;
    public void Execute(object? parameter) => action();
    public event EventHandler? CanExecuteChanged;
    public void Refresh() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}

/// <summary>Связывает ввод пользователя с независимым вычислителем булевых функций.</summary>
public sealed class BooleanViewModel : INotifyPropertyChanged
{
    private string numberN = "3", number = "11", formula = "(p | q) -> r", compareN = "3";
    private string left = "(p & q) | (p & !q)", right = "p";
    private bool leftNumber, rightNumber;
    private int inputTab, resultTab;
    private DataView? table;
    private string dnf = "", cnf = "", derivation = "", summary = "", comparison = "";
    private string status = "Выберите способ задания функции или загрузите пример.";
    private string dnfCost = "", cnfCost = "";

    public string NumberN { get => numberN; set => Edit(ref numberN, value); }
    public string Number { get => number; set => Edit(ref number, value); }
    public string Formula { get => formula; set => Edit(ref formula, value); }
    public string CompareN { get => compareN; set => Edit(ref compareN, value); }
    public string Left { get => left; set => Edit(ref left, value); }
    public string Right { get => right; set => Edit(ref right, value); }
    public bool LeftNumber { get => leftNumber; set => Edit(ref leftNumber, value); }
    public bool RightNumber { get => rightNumber; set => Edit(ref rightNumber, value); }
    public int InputTab { get => inputTab; set => Edit(ref inputTab, value); }
    public int ResultTab { get => resultTab; set { resultTab = value; PropertyChanged?.Invoke(this, new(nameof(ResultTab))); } }
    public DataView? Table => table;
    public string Dnf => dnf;
    public string Cnf => cnf;
    public string Derivation => derivation;
    public string Summary => summary;
    public string Comparison => comparison;
    public string Status => status;
    public string DnfCost => dnfCost;
    public string CnfCost => cnfCost;
    public string Complexity => "Таблица содержит 2ⁿ строк. Число переменных ограничено 10 (1024 строки). При больших n объём растёт экспоненциально.";
    public string Operators => "¬ / ! / not — НЕ; ∧ / & / and — И; ∨ / | / or — ИЛИ; ^ — исключающее ИЛИ; -> — импликация; = — эквивалентность. Также доступны && и ||.";
    public string Priorities => "Приоритет от высокого к низкому: НЕ, И, ^, ИЛИ, ->, =. Импликация группируется справа; остальные бинарные операции — слева. Скобки задают явный порядок.";
    public string Scenario => "Условие аренды из ЛР1: p — машина доступна; q — пользователь авторизован; r — уже есть активная аренда. Разрешение: p ∧ q ∧ ¬r.";
    public BooleanCommand NumberCommand { get; }
    public BooleanCommand DnfCommand { get; }
    public BooleanCommand CnfCommand { get; }
    public BooleanCommand FormulaCommand { get; }
    public BooleanCommand CompareCommand { get; }
    public BooleanCommand NumberPresetCommand { get; }
    public BooleanCommand FormulaPresetCommand { get; }
    public BooleanCommand EquivalentPresetCommand { get; }
    public BooleanCommand ScenarioCommand { get; }
    public BooleanCommand CounterexampleCommand { get; }
    public BooleanCommand CopyDnfCommand { get; }
    public BooleanCommand CopyCnfCommand { get; }
    public event PropertyChangedEventHandler? PropertyChanged;

    public BooleanViewModel()
    {
        NumberCommand = new(() => { Safely(AnalyzeNumber); ResultTab = 0; });
        DnfCommand = new(() => { Safely(AnalyzeNumber); ResultTab = 1; });
        CnfCommand = new(() => { Safely(AnalyzeNumber); ResultTab = 1; });
        FormulaCommand = new(() => { Safely(AnalyzeFormula); ResultTab = 0; });
        CompareCommand = new(() => { Safely(Compare); ResultTab = 0; });
        NumberPresetCommand = new(() => { InputTab = 0; NumberN = "3"; Number = "11"; NumberCommand.Execute(null); });
        FormulaPresetCommand = new(() => { InputTab = 1; Formula = "(p | q) -> r"; FormulaCommand.Execute(null); });
        EquivalentPresetCommand = new(() => LoadComparison("(p & q) | (p & !q)", "p"));
        ScenarioCommand = new(() => LoadComparison("p & q & !r", "!(!p | !q | r)"));
        CounterexampleCommand = new(() => LoadComparison("p | q", "p & q"));
        CopyDnfCommand = new(() => Copy(Dnf), () => Dnf.Length > 0);
        CopyCnfCommand = new(() => Copy(Cnf), () => Cnf.Length > 0);
    }
    public void AnalyzeNumber()
    {
        var function = TruthFunction.FromNumber(ReadN(NumberN), Number);
        Display(function);
        derivation = "Бит t номера задаёт f(t); строки идут от 0 до 2ⁿ−1.\n" +
            "Первая переменная — старший бит набора.\n" +
            "Двоичный номер (старший бит слева): " + string.Concat(function.Values.Reverse().Select(x => x ? '1' : '0'));
        Finish();
    }
    public void AnalyzeFormula()
    {
        var parsed = LogicParser.Parse(Formula);
        Display(TruthFunction.FromParsed(parsed));
        derivation = "Лексемы: " + string.Join(" ", parsed.Tokens.Select(t => t.Text)) +
            "\n\nОбратная польская запись: " + parsed.RpnText +
            "\n\nРазвёртка в базис {¬, ∧, ∨}:\n" + parsed.BasisFormula +
            "\n\nA → B ≡ ¬A ∨ B\nA ⊕ B ≡ (A ∧ ¬B) ∨ (¬A ∧ B)\nA = B ≡ (A ∧ B) ∨ (¬A ∧ ¬B)";
        Finish();
    }
    public void Compare()
    {
        var result = TruthFunction.Compare(new(LeftNumber, Left), new(RightNumber, Right),
            LeftNumber || RightNumber ? ReadN(CompareN) : 3);
        Display(result.Left, result.Right);
        comparison = result.Equivalent ? "Функции эквивалентны. Контр-слова нет: значения совпали на всех наборах." :
            $"Функции неэквивалентны. Первое контр-слово: {result.CounterWord}, t = {result.CounterIndex}; слева {(result.LeftValue == true ? 1 : 0)}, справа {(result.RightValue == true ? 1 : 0)}.";
        derivation = "Общий порядок переменных: " + string.Join(", ", result.Left.Variables) +
            "\nСравниваются все строки одной общей таблицы.\nНомер левой функции: " + result.Left.Number +
            "\nНомер правой функции: " + result.Right.Number;
        Finish();
    }
    private void Display(TruthFunction function, TruthFunction? other = null)
    {
        var data = new DataTable();
        // Служебные заголовки не совпадают с допустимыми именами переменных t и f.
        data.Columns.Add("№ строки", typeof(int));
        foreach (var name in function.Variables) data.Columns.Add(name, typeof(int));
        data.Columns.Add(other is null ? "f (значение)" : "f₁", typeof(int));
        if (other is not null) data.Columns.Add("f₂", typeof(int));
        for (int t = 0; t < function.RowCount; t++)
        {
            var cells = new List<object> { t };
            for (int i = 0; i < function.Variables.Count; i++) cells.Add((t >> (function.Variables.Count - i - 1)) & 1);
            cells.Add(function.Values[t] ? 1 : 0);
            if (other is not null) cells.Add(other.Values[t] ? 1 : 0);
            data.Rows.Add(cells.ToArray());
        }
        table = data.DefaultView;
        var d = function.BuildNormalForm(true); var c = function.BuildNormalForm(false);
        dnf = d.Formula; cnf = c.Formula;
        dnfCost = $"Литералов: {d.Literals}; {d.TermName}: {d.Terms}.";
        cnfCost = $"Литералов: {c.Literals}; {c.TermName}: {c.Terms}.";
        summary = $"Переменные: {(function.Variables.Count == 0 ? "нет (константа)" : string.Join(", ", function.Variables))}; строк: {function.RowCount}; номер: {function.Number}.";
        if (other is not null) summary += " Формы ниже построены для левой функции.";
        comparison = "";
    }
    private void LoadComparison(string a, string b)
    {
        InputTab = 2; LeftNumber = RightNumber = false; Left = a; Right = b; CompareN = "3";
        CompareCommand.Execute(null);
    }
    private static int ReadN(string text) => int.TryParse(text, out int n) ? n : throw new LogicException("Число переменных должно быть целым.");
    private void Finish() { status = "Вычисление завершено. Формы построены по таблице истинности."; Refresh(); }
    private void Safely(Action action)
    {
        Clear();
        try { action(); }
        catch (ArgumentException ex) { status = ex.Message; Refresh(); }
    }
    private void Copy(string text)
    {
        try { Clipboard.SetText(text); status = "Формула скопирована в буфер обмена."; }
        catch (System.Runtime.InteropServices.COMException) { status = "Буфер обмена занят. Повторите копирование."; }
        Refresh();
    }
    private void Edit<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value; Clear(); status = "Ввод изменён. Выполните расчёт повторно.";
        PropertyChanged?.Invoke(this, new(name)); Refresh();
    }
    // Удаляем устаревшие таблицу и формулы при любой правке исходных данных.
    private void Clear() { table = null; dnf = cnf = derivation = summary = comparison = dnfCost = cnfCost = ""; }
    private void Refresh()
    {
        PropertyChanged?.Invoke(this, new(string.Empty));
        CopyDnfCommand.Refresh(); CopyCnfCommand.Refresh();
    }
}
