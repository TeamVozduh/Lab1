using System.Windows.Controls;

namespace Lab1.BooleanFunctions;

/// <summary>Представление только устанавливает контекст; вычисления выполняет модель представления.</summary>
public partial class BooleanView : UserControl
{
    public BooleanViewModel Model { get; } = new();
    public BooleanView()
    {
        InitializeComponent();
        DataContext = Model;
    }
}
