using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace Lab1.Help;

/// <summary>Кнопка «?» открывает справку именно той страницы, в заголовке которой находится.</summary>
public sealed class HelpButton : Button
{
    public static readonly DependencyProperty TopicProperty = DependencyProperty.Register(
        nameof(Topic), typeof(HelpTopic), typeof(HelpButton),
        new PropertyMetadata(HelpTopic.Contracts, (owner, _) => ((HelpButton)owner).UpdateDescription()));
    public HelpTopic Topic { get => (HelpTopic)GetValue(TopicProperty); set => SetValue(TopicProperty, value); }

    public HelpButton()
    {
        // Собственный стиль сохраняет компактный размер рядом с заголовком вкладки.
        Style = new Style(typeof(Button));
        Content = "?"; Width = Height = 24; Padding = new Thickness(0);
        Margin = new Thickness(7, 0, 0, 0);
        FontSize = 15; FontWeight = FontWeights.Bold;
        Foreground = new SolidColorBrush(Color.FromRgb(29, 78, 216));
        Background = new SolidColorBrush(Color.FromRgb(239, 246, 255));
        BorderBrush = new SolidColorBrush(Color.FromRgb(147, 197, 253));
        Cursor = System.Windows.Input.Cursors.Hand;
        UpdateDescription();
    }

    private void UpdateDescription()
    {
        string title = "Справка: " + HelpContent.Get(Topic).Title;
        ToolTip = title;
        AutomationProperties.SetName(this, title);
    }

    protected override void OnClick()
    {
        base.OnClick();
        var owner = Window.GetWindow(this);
        // У одного главного окна одна справка: повторный щелчок меняет статью, не создавая копий.
        var help = owner?.OwnedWindows.OfType<HelpWindow>().FirstOrDefault();
        if (help is null)
        {
            help = new HelpWindow();
            if (owner?.IsVisible == true) { help.Owner = owner; help.WindowStartupLocation = WindowStartupLocation.CenterOwner; }
        }
        help.ShowArticle(HelpContent.Get(Topic));
        help.Show();
        help.Activate();
    }
}
