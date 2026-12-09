using System.ComponentModel;
using System.Data;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;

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
    // На первом этапе создан интерфейс; исполнитель подключается в версии 02_backend.
    public void AnalyzeNumber() => Preview();
    public void AnalyzeFormula() => Preview();
    public void Compare() => Preview();
    private void Preview()
    {
        status = "Макет ЛР4: поля и команды готовы. Вычислитель подключён в версии 02_backend.";
        Refresh();
    }
    private void LoadComparison(string a, string b)
    {
        InputTab = 2; LeftNumber = RightNumber = false; Left = a; Right = b; CompareN = "3";
        CompareCommand.Execute(null);
    }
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
