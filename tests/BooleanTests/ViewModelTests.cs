using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;
using Lab1.BooleanFunctions;
using Xunit;

namespace BooleanTests;

public sealed class ViewModelTests
{
    // WPF и буфер обмена требуют STA; исключения из потока возвращаются тестовому раннеру.
    private static void Sta(Action action)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try { action(); } catch (Exception ex) { error = ex; }
            finally { Dispatcher.CurrentDispatcher.InvokeShutdown(); }
        });
        thread.SetApartmentState(ApartmentState.STA); thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(30)), "Поток WPF не завершился.");
        if (error is not null) ExceptionDispatchInfo.Capture(error).Throw();
    }

    [Fact]
    public void PresetsFillTablesAndEditingInvalidatesOldResults() => Sta(() =>
    {
        var vm = new BooleanViewModel();
        vm.NumberPresetCommand.Execute(null);
        Assert.Equal(8, vm.Table!.Count); Assert.Contains("9", vm.DnfCost);
        Assert.True(vm.CopyDnfCommand.CanExecute(null));
        vm.Number = "12";
        Assert.Null(vm.Table); Assert.Empty(vm.Dnf); Assert.False(vm.CopyDnfCommand.CanExecute(null));
        vm.FormulaPresetCommand.Execute(null); Assert.Contains("Обратная польская", vm.Derivation);
        vm.EquivalentPresetCommand.Execute(null); Assert.Contains("Контр-слова нет", vm.Comparison);
        vm.ScenarioCommand.Execute(null); Assert.Equal(8, vm.Table!.Count);
        vm.CounterexampleCommand.Execute(null); Assert.Contains("01", vm.Comparison);
        vm.DnfCommand.Execute(null); Assert.Equal(1, vm.ResultTab);
    });

    [Fact]
    public void ErrorClearsSuccessfulResultAndIsShownInStatus() => Sta(() =>
    {
        var vm = new BooleanViewModel(); vm.NumberPresetCommand.Execute(null);
        vm.Formula = "p &"; vm.FormulaCommand.Execute(null);
        Assert.Null(vm.Table); Assert.Empty(vm.Dnf); Assert.Contains("операнда", vm.Status);
        vm.NumberN = "много"; vm.NumberCommand.Execute(null); Assert.Contains("целым", vm.Status);
    });

    [Fact]
    public void TableSupportsVariablesNamedTAndFAndTenVariableNumber() => Sta(() =>
    {
        var vm = new BooleanViewModel { Formula = "t & f" }; vm.FormulaCommand.Execute(null);
        Assert.Equal(4, vm.Table!.Count);
        vm.NumberN = "10"; vm.Number = "11"; vm.NumberCommand.Execute(null);
        Assert.Equal(1024, vm.Table!.Count);
    });

    [Fact]
    public void RealWindowRendersAndBindingsReadOutputs() => Sta(() =>
    {
        var view = new BooleanView();
        var window = new Window { Content = view, Width = 1280, Height = 820, ShowInTaskbar = false };
        try
        {
            window.Show();
            view.Model.NumberPresetCommand.Execute(null); window.UpdateLayout();
            var grid = Descendants<DataGrid>(view).Single();
            Assert.Equal(8, grid.Items.Count); Assert.Equal(5, grid.Columns.Count);
            foreach (var box in Descendants<TextBox>(view).Where(b => b.IsReadOnly))
            {
                var binding = box.GetBindingExpression(TextBox.TextProperty);
                Assert.NotNull(binding); Assert.False(binding!.HasError);
                Assert.Equal(BindingMode.OneWay, binding.ParentBinding.Mode);
            }
            view.Model.FormulaPresetCommand.Execute(null); window.UpdateLayout();
            Assert.Equal(8, grid.Items.Count);
        }
        finally { window.Close(); }
    });

    private static IEnumerable<T> Descendants<T>(DependencyObject root) where T : DependencyObject
    {
        for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(root, i);
            if (child is T result) yield return result;
            foreach (var nested in Descendants<T>(child)) yield return nested;
        }
    }
}
