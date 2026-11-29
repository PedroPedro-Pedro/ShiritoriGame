using Microsoft.Maui.Controls;
using GeminiShiritori.ViewModels;

namespace GeminiShiritori;

public partial class MainPage : ContentPage
{
    public MainPage(MainViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
