using System;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;

namespace PawApp.Pages;

public partial class SplashPage : ContentPage
{
    public SplashPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        // Wait for 2 seconds
        await Task.Delay(2000);

        // Navigate to OpeningPage using absolute routing to clear the back stack
        await Shell.Current.GoToAsync("//OpeningPage");
    }
}
