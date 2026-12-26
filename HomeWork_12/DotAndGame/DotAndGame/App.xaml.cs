namespace DotAndGame;

public partial class App : Application
{
    public App() => InitializeComponent();
    protected override Window CreateWindow(IActivationState? activationState)
    {
        var page = new MainPage();
        var window = new Window(page) { Title = "Точка", Width = 930, MinimumWidth = 640, MinimumHeight = 420, Height = 680 };
        window.Destroying += (_, _) => page.Disconnect();
        return window;
    }
}

