using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Lab1.Help;

/// <summary>Немодальное окно справки не изменяет ввод и не сбрасывает расчёт основной страницы.</summary>
public sealed class HelpWindow : Window
{
    private readonly StackPanel sections = new() { Margin = new Thickness(22, 16, 22, 20) };
    private readonly ScrollViewer scroll;

    public HelpWindow()
    {
        Width = 700; Height = 650; MinWidth = 440; MinHeight = 340;
        MaxHeight = SystemParameters.WorkArea.Height;
        ShowInTaskbar = false; Background = Brushes.White;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        var panel = new DockPanel { Background = Brushes.White };
        var footer = new DockPanel { Margin = new Thickness(16, 10, 16, 14), LastChildFill = true };
        var close = new Button { Content = "Закрыть", IsCancel = true, MinWidth = 100, Padding = new Thickness(12, 6, 12, 6) };
        close.Click += (_, _) => Close();
        DockPanel.SetDock(close, Dock.Right); footer.Children.Add(close);
        footer.Children.Add(new TextBlock { Text = "Закрыть справку можно клавишей Esc.", VerticalAlignment = VerticalAlignment.Center, Foreground = Brushes.DimGray });
        DockPanel.SetDock(footer, Dock.Bottom); panel.Children.Add(footer);
        scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = sections };
        panel.Children.Add(scroll); Content = panel;
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { e.Handled = true; Close(); } };
    }

    public void ShowArticle(HelpArticle article)
    {
        Title = "Справка — " + article.Title;
        sections.Children.Clear();
        sections.Children.Add(new TextBlock { Text = article.Title, FontSize = 22, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12) });
        foreach (var section in article.Sections)
        {
            sections.Children.Add(new TextBlock { Text = section.Title, FontSize = 16, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 5) });
            sections.Children.Add(new TextBlock { Text = section.Text, FontSize = 14, LineHeight = 22, TextWrapping = TextWrapping.Wrap });
        }
        scroll.ScrollToTop();
    }
}
