using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Shapes;

namespace SoundGamesFX;

// barra de título própria: o WPF só deixa a janela transparente sem a moldura do Windows
partial class MainWindow
{
    readonly ContentControl body = new();

    void SetupShell()
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        ResizeMode = ResizeMode.CanResizeWithGrip;

        var bar = new DockPanel { Height = 34, Background = System.Windows.Media.Brushes.Transparent };
        bar.Children.Add(TitleButton("✕", Close));
        bar.Children.Add(TitleButton("—", Hide));
        bar.Children.Add(new TextBlock { Text = Title, Margin = new(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center });
        bar.MouseLeftButtonDown += (_, e) => { if (e.ButtonState == MouseButtonState.Pressed) DragMove(); };

        var shell = new DockPanel();
        DockPanel.SetDock(bar, Dock.Top);
        shell.Children.Add(bar);
        shell.Children.Add(body);
        Content = shell;
    }

    static Button TitleButton(string text, Action action)
    {
        var button = new Button { Content = text, Width = 44, Padding = new(0), BorderThickness = new(0), Background = System.Windows.Media.Brushes.Transparent };
        DockPanel.SetDock(button, Dock.Right);
        button.SetResourceReference(Control.ForegroundProperty, "TextFillColorPrimaryBrush");
        button.Click += (_, _) => action();
        return button;
    }

    // três traços desenhados, sempre no centro do botão
    static Button Burger()
    {
        var lines = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        for (int i = 0; i < 3; i++)
        {
            var line = new Rectangle { Width = 16, Height = 2, RadiusX = 1, RadiusY = 1, Margin = new(0, 1.5, 0, 1.5) };
            line.SetResourceReference(Shape.FillProperty, "TextFillColorPrimaryBrush");
            lines.Children.Add(line);
        }
        return new Button
        {
            Content = lines, Width = 26, Height = 22, MinWidth = 0, MinHeight = 0, Padding = new(0), Margin = new(16, 6, 0, 10),
            Background = System.Windows.Media.Brushes.Transparent, HorizontalAlignment = HorizontalAlignment.Left, ToolTip = "Menu"
        };
    }
}
