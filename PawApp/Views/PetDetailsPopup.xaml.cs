using PawApp.Pages;

namespace PawApp.Views;

public partial class PetDetailsPopup : ContentView
{
    public event EventHandler? Closed;

    private readonly string _ownerPhone;
    private readonly string _emergencyPhone;

    public PetDetailsPopup(PetInStoreViewModel petViewModel)
    {
        InitializeComponent();

        // Map Pet Data
        PetNameLabel.Text = petViewModel.PetName;
        PetBreedLabel.Text = petViewModel.Breed;
        PetAgeLabel.Text = petViewModel.AgeText;

        // Map Contact Data
        OwnerNameLabel.Text = petViewModel.OwnerName;
        OwnerPhoneLabel.Text = petViewModel.OwnerPhone;
        
        EmergencyNameLabel.Text = petViewModel.EmergencyContactName;
        EmergencyPhoneLabel.Text = petViewModel.EmergencyContactNumber;

        _ownerPhone = petViewModel.OwnerPhone ?? "";
        _emergencyPhone = petViewModel.EmergencyContactNumber ?? "";
    }

    private void OnCloseTapped(object? sender, EventArgs e)
    {
        Closed?.Invoke(this, EventArgs.Empty);
    }

    private void OnCallPrimaryClicked(object? sender, EventArgs e)
    {
        DialNumber(_ownerPhone);
    }

    private void OnCallEmergencyClicked(object? sender, EventArgs e)
    {
        DialNumber(_emergencyPhone);
    }

    private async void DialNumber(string number)
    {
        if (string.IsNullOrWhiteSpace(number) || number == "No Number" || number == "None")
        {
            if (Application.Current?.MainPage != null)
            {
                await Application.Current.MainPage.DisplayAlert("Error", "No valid phone number provided.", "OK");
            }
            return;
        }

        try
        {
            if (PhoneDialer.Default.IsSupported)
            {
                PhoneDialer.Default.Open(number);
            }
            else
            {
                if (Application.Current?.MainPage != null)
                {
                    await Application.Current.MainPage.DisplayAlert("Not Supported", "Phone dialing is not supported on this device.", "OK");
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to open dialer: {ex.Message}");
        }
    }
}
