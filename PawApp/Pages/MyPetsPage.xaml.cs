using PawApp.Shared.Interfaces;
using PawApp.Shared.Models;

namespace PawApp.Pages;

public partial class MyPetsPage : ContentPage
{
    private readonly IPetService _petService;
    private readonly IAuthService _authService;

    public MyPetsPage(IPetService petService, IAuthService authService)
    {
        InitializeComponent();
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

        var pets = await _petService.GetPetsByOwnerAsync(user.Id!);

        // Create display info for each pet
        var petViewModels = pets.Select(p => new PetViewModel
        {
            Pet = p,
            DisplayInfo = $"{p.Type} • {p.Age} year{(p.Age != 1 ? "s" : "")} old"
        }).ToList();

        PetsCollection.ItemsSource = petViewModels;
    }

    private async void OnPetTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is PetViewModel vm)
        {
            await Navigation.PushAsync(new PetDetailsPage(vm.Pet));
        }
    }

    private class PetViewModel
    {
        public Pet Pet { get; set; } = null!;
        public string DisplayInfo { get; set; } = "";

        // Expose Pet properties for binding
        public string? Name => Pet.Name;
        public string? Breed => Pet.Breed;
        public string? Type => Pet.Type;
        public int Age => Pet.Age;

        // Dynamic emoji based on pet type
        public string Emoji => GetEmojiForType(Pet.Type);

        private static string GetEmojiForType(string? type)
        {
            return type?.ToLower() switch
            {
                "dog" => "🐶",
                "cat" => "🐱",
                "bird" => "🐦",
                "rabbit" => "🐰",
                "hamster" => "🐹",
                _ => "🐾"
            };
        }
    }
}
