using Microsoft.Maui.Controls;
namespace GeminiShiritori;

public partial class App : Application
{
    public App(MainPage mainPage)
    {
        InitializeComponent();
        MainPage = mainPage;
    }
}
