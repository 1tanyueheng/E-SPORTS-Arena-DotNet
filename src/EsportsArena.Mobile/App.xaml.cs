using System.Globalization;

namespace EsportsArena.Mobile;

public partial class App : Application
{
    public App()
    {
        var enCulture = new CultureInfo("en-US");
        CultureInfo.DefaultThreadCurrentCulture = enCulture;
        CultureInfo.DefaultThreadCurrentUICulture = enCulture;

        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(new AppShell());
    }
}
