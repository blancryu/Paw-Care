using PawApp.Shared.Interfaces;
using PawApp.Shared.Models;

namespace PawApp.Pages;

public partial class BookStayPage : ContentPage
{
    private readonly IBookingService _bookingService;
    private readonly IPetService _petService;
    private readonly IAuthService _authService;

    private List<Pet> _pets = new();
    private const decimal CostPerHour = 50.00m;

    public BookStayPage(IBookingService bookingService, IPetService petService, IAuthService authService)
    {
        InitializeComponent();
        _bookingService = bookingService;
        _petService = petService;
        _authService = authService;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadPetsAsync();
    }

    private async Task LoadPetsAsync()
    {
        var user = await _authService.GetCurrentUserAsync();
        if (user == null) return;

        _pets = await _petService.GetPetsByOwnerAsync(user.Id!);

        PetPicker.ItemsSource = _pets.Select(p => p.Name).ToList();
    }

    private void OnHoursChanged(object? sender, TextChangedEventArgs e)
    {
        if (int.TryParse(HoursEntry.Text, out var hours) && hours > 0)
        {
            var total = hours * CostPerHour;
            TotalCostLabel.Text = $"₱{total:N2}";
        }
        else
        {
            TotalCostLabel.Text = "₱0.00";
        }
    }

    private async void OnConfirmClicked(object? sender, EventArgs e)
    {
        if (PetPicker.SelectedIndex < 0)
        {
            await DisplayAlertAsync("Error", "Please select a pet.", "OK");
            return;
        }

        if (!int.TryParse(HoursEntry.Text, out var hours) || hours <= 0)
        {
            await DisplayAlertAsync("Error", "Please enter a valid number of hours.", "OK");
            return;
        }

        var user = await _authService.GetCurrentUserAsync();
        if (user == null)
        {
            await DisplayAlertAsync("Error", "Session expired. Please log in again.", "OK");
            return;
        }

        var selectedPet = _pets[PetPicker.SelectedIndex];
        var total = hours * CostPerHour;

        var booking = new Booking
        {
            PetId = selectedPet.Id,
            PetName = selectedPet.Name,
            OwnerId = user.Id,
            StartDate = StartDatePicker.Date ?? DateTime.Today,
            DropOffTime = DropOffTimePicker.Time ?? TimeSpan.Zero,
            Hours = hours,
            CostPerHour = CostPerHour,
            TotalCost = total,
            Status = "Pending"
        };

        var success = await _bookingService.CreateBookingAsync(booking);

        if (!success)
        {
            await DisplayAlertAsync("Error", "Failed to create booking. Please try again.", "OK");
            return;
        }

        await DisplayAlertAsync("Success", $"Booking confirmed for {selectedPet.Name}!\nTotal: ₱{total:N2}", "OK");
        await Shell.Current.GoToAsync("..");
    }
}
