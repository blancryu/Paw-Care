using PawApp.Shared.Helpers;
using PawApp.Shared.Interfaces;
using PawApp.Shared.Models;

namespace PawApp.Pages;

public partial class AddPetPage : ContentPage
{
    private readonly IPetService _petService;
    private readonly IAuthService _authService;

    public AddPetPage(IPetService petService, IAuthService authService)
    {
        InitializeComponent();
        _petService = petService;
        _authService = authService;
    }

    private async void OnAddPetClicked(object? sender, EventArgs e)
    {
        var name = PetNameEntry.Text ?? string.Empty;
        var type = PetTypePicker.SelectedItem?.ToString() ?? string.Empty;
        var breed = BreedEntry.Text ?? string.Empty;
        var ageText = AgeEntry.Text ?? "0";
        var sex = SexPicker.SelectedItem?.ToString() ?? string.Empty;
        var size = SizePicker.SelectedItem?.ToString() ?? string.Empty;
        var vaccinatedText = VaccinatedPicker.SelectedItem?.ToString() ?? string.Empty;
        var notes = NotesEditor.Text ?? string.Empty;

        if (!Validators.CheckRequired(name))
        {
            await DisplayAlertAsync("Error", "Pet name is required.", "OK");
            return;
        }

        if (!Validators.CheckRequired(type))
        {
            await DisplayAlertAsync("Error", "Please select a pet type.", "OK");
            return;
        }

        if (!int.TryParse(ageText, out var age) || age < 0)
        {
            await DisplayAlertAsync("Error", "Please enter a valid age.", "OK");
            return;
        }

        if (!Validators.CheckRequired(sex))
        {
            await DisplayAlertAsync("Error", "Please select a sex.", "OK");
            return;
        }

        if (!Validators.CheckRequired(size))
        {
            await DisplayAlertAsync("Error", "Please select a size.", "OK");
            return;
        }

        if (!Validators.CheckRequired(vaccinatedText))
        {
            await DisplayAlertAsync("Error", "Please select vaccination status.", "OK");
            return;
        }

        var isVaccinated = vaccinatedText == "Yes";

        var user = await _authService.GetCurrentUserAsync();
        if (user == null)
        {
            await DisplayAlertAsync("Error", "Session expired. Please log in again.", "OK");
            return;
        }

        var pet = new Pet
        {
            OwnerId = user.Id,
            Name = name,
            Type = type,
            Breed = breed,
            Age = age,
            Sex = sex,
            Size = size,
            IsVaccinated = isVaccinated,
            Notes = notes
        };

        var success = await _petService.AddPetAsync(pet);

        if (!success)
        {
            await DisplayAlertAsync("Error", "Failed to add pet. Please try again.", "OK");
            return;
        }

        await DisplayAlertAsync("Success", $"{name} has been added!", "OK");
        await Shell.Current.GoToAsync("..");
    }
}
