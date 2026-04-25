using PawApp.Shared.Interfaces;
using PawApp.Shared.Models;
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace PawApp.Pages;

public partial class PetsInStorePage : ContentPage, INotifyPropertyChanged
{
    private readonly IBookingService _bookingService;
    private readonly IPetService _petService;
    private readonly IAuthService _authService;
    private PawApp.Views.PetDetailsPopup? _detailsPopup;

    // Backing store — loaded once, filtered locally
    private readonly List<PetInStoreViewModel> _allPets = new();
    private string _activeFilter = "All";
    private string _searchText = string.Empty;

    public ObservableCollection<PetInStoreViewModel> PetsInStore { get; } = new();

    public PetsInStorePage(IBookingService bookingService, IPetService petService, IAuthService authService)
    {
        InitializeComponent();
        _bookingService = bookingService;
        _petService = petService;
        _authService = authService;
        BindingContext = this;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadPetsInStoreAsync();
    }

    private async Task LoadPetsInStoreAsync()
    {
        try
        {
            // Clear existing items
            _allPets.Clear();
            PetsInStore.Clear();

            // Load all bookings with Status == "Ongoing"
            var allBookings = await _bookingService.GetAllBookingsAsync();
            var ongoingBookings = allBookings.Where(b => b.Status == "Ongoing").ToList();

            System.Diagnostics.Debug.WriteLine($"[PETSINSTORE] Found {ongoingBookings.Count} ongoing bookings");

            // Extract unique PetIds and fetch pet details
            var uniquePetIds = ongoingBookings.Select(b => b.PetId).Distinct().ToList();

            foreach (var petId in uniquePetIds)
            {
                if (string.IsNullOrEmpty(petId)) continue;

                // Find the booking for this pet to get owner info
                var booking = ongoingBookings.FirstOrDefault(b => b.PetId == petId);
                if (booking == null) continue;

                // Fetch pet details
                var pet = await _petService.GetPetByIdAsync(petId);
                if (pet == null)
                {
                    System.Diagnostics.Debug.WriteLine($"[PETSINSTORE] Could not find pet with ID: {petId}");
                    continue;
                }

                // Fetch owner complete details (need phone numbers for the popup)
                string ownerName = "Unknown";
                string ownerPhone = "No Number";
                string emergencyName = "None";
                string emergencyNum = "None";

                if (!string.IsNullOrEmpty(booking.OwnerId))
                {
                    var owner = await _authService.GetFullProfileAsync(booking.OwnerId);
                    if (owner != null)
                    {
                        ownerName = owner.FullName ?? "Unknown";
                        ownerPhone = owner.Phone ?? "No Number";
                        emergencyName = owner.EmergencyContactName ?? "None";
                        emergencyNum = owner.EmergencyContactNumber ?? "None";
                    }
                }

                // Create view model — PetType is mapped directly from pet.Type
                var petViewModel = new PetInStoreViewModel
                {
                    PetId = pet.Id ?? petId,
                    PetName = pet.Name ?? "Unknown",
                    OwnerName = ownerName,
                    OwnerPhone = ownerPhone,
                    EmergencyContactName = emergencyName,
                    EmergencyContactNumber = emergencyNum,
                    Breed = pet.Breed ?? "Unknown",
                    Age = pet.Age,
                    IsVaccinated = pet.IsVaccinated,
                    Notes = pet.Notes ?? "",
                    PetType = pet.Type ?? string.Empty   // directly from Pet.Type
                };

                _allPets.Add(petViewModel);
                System.Diagnostics.Debug.WriteLine($"[PETSINSTORE] Loaded pet: {petViewModel.PetName}, Owner: {ownerName}, Type: {petViewModel.PetType}");
            }

            // Apply current search + filter to populate PetsInStore
            FilterPets();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[PETSINSTORE] Error loading pets: {ex.Message}");
            await DisplayAlertAsync("Error", "Failed to load pets in store. Please try again.", "OK");
        }
    }

    // ── Search & Filter ──

    private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
    {
        _searchText = e.NewTextValue ?? string.Empty;
        FilterPets();
    }

    private void OnFilterChipClicked(object sender, EventArgs e)
    {
        if (sender is Button btn && btn.CommandParameter is string category)
        {
            _activeFilter = category;
            UpdateChipStyles();
            FilterPets();
        }
    }

    /// <summary>
    /// Applies the active search text and category filter to _allPets,
    /// then repopulates PetsInStore. All null checks are guarded.
    /// </summary>
    private void FilterPets()
    {
        var search = _searchText.Trim();

        var filtered = _allPets.Where(p =>
        {
            // ── Search: partial, case-insensitive match on pet name or owner name ──
            bool matchesSearch = string.IsNullOrEmpty(search)
                || (p.PetName ?? string.Empty).Contains(search, StringComparison.OrdinalIgnoreCase)
                || (p.OwnerName ?? string.Empty).Contains(search, StringComparison.OrdinalIgnoreCase);

            // ── Category filter ──
            bool matchesCategory = _activeFilter switch
            {
                "All"    => true,
                "Dogs"   => (p.PetType ?? string.Empty).Equals("dog",  StringComparison.OrdinalIgnoreCase)
                         || (p.PetType ?? string.Empty).Equals("dogs", StringComparison.OrdinalIgnoreCase),
                "Cats"   => (p.PetType ?? string.Empty).Equals("cat",  StringComparison.OrdinalIgnoreCase)
                         || (p.PetType ?? string.Empty).Equals("cats", StringComparison.OrdinalIgnoreCase),
                "Birds"  => (p.PetType ?? string.Empty).Equals("bird",  StringComparison.OrdinalIgnoreCase)
                         || (p.PetType ?? string.Empty).Equals("birds", StringComparison.OrdinalIgnoreCase),
                // Others = any type that is NOT dog, cat, or bird (including null/empty)
                "Others" => !new[] { "dog", "dogs", "cat", "cats", "bird", "birds" }
                                .Contains((p.PetType ?? string.Empty).ToLowerInvariant()),
                _        => true
            };

            return matchesSearch && matchesCategory;
        }).ToList();

        PetsInStore.Clear();
        foreach (var item in filtered)
            PetsInStore.Add(item);

        // Update empty state
        bool hasNoAll = _allPets.Count == 0;
        bool hasNoResults = filtered.Count == 0;

        EmptyStateLayout.IsVisible = hasNoResults;
        PetsContainer.IsVisible = !hasNoResults;

        if (hasNoAll)
        {
            EmptyStateTitle.Text = "No pets in store";
            EmptyStateSubtitle.Text = "No pets are currently checked in";
        }
        else if (hasNoResults)
        {
            EmptyStateTitle.Text = "No pets found";
            EmptyStateSubtitle.Text = "Try adjusting your search or filter";
        }

        OnPropertyChanged(nameof(PetsInStore));
    }

    /// <summary>
    /// Updates all filter chip buttons to reflect which one is active.
    /// Active: Primary orange background + white bold text.
    /// Inactive: Gray100 background + Gray600 normal text.
    /// </summary>
    private void UpdateChipStyles()
    {
        var chips = new Dictionary<string, Button>
        {
            ["All"]    = ChipAll,
            ["Dogs"]   = ChipDogs,
            ["Cats"]   = ChipCats,
            ["Birds"]  = ChipBirds,
            ["Others"] = ChipOthers
        };

        var primary  = (Color)Application.Current!.Resources["Primary"];
        var white    = (Color)Application.Current!.Resources["White"];
        var gray100  = (Color)Application.Current!.Resources["Gray100"];
        var gray600  = (Color)Application.Current!.Resources["Gray600"];

        foreach (var kv in chips)
        {
            bool isActive = kv.Key == _activeFilter;
            kv.Value.BackgroundColor = isActive ? primary : gray100;
            kv.Value.TextColor       = isActive ? white   : gray600;
            kv.Value.FontAttributes  = isActive ? FontAttributes.Bold : FontAttributes.None;
        }
    }

    public new event PropertyChangedEventHandler? PropertyChanged;

    protected new void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    // ── Popup Logic ──

    public async void ShowPetDetails(PetInStoreViewModel petViewModel)
    {
        if (Content is Grid rootGrid)
        {
            if (_detailsPopup != null)
            {
                rootGrid.Remove(_detailsPopup);
            }

            _detailsPopup = new PawApp.Views.PetDetailsPopup(petViewModel);
            _detailsPopup.HorizontalOptions = LayoutOptions.Fill;
            _detailsPopup.VerticalOptions = LayoutOptions.Fill;
            
            _detailsPopup.Closed += async (s, e) =>
            {
                if (_detailsPopup != null)
                {
                    await _detailsPopup.FadeToAsync(0, 200);
                    rootGrid.Remove(_detailsPopup);
                    _detailsPopup = null;
                }
            };

            rootGrid.Add(_detailsPopup);
            _detailsPopup.Opacity = 0;
            await _detailsPopup.FadeToAsync(1, 250);
        }
    }

    private void OnViewDetailsClicked(object sender, EventArgs e)
    {
        if (sender is Button button && button.CommandParameter is PetInStoreViewModel pet)
        {
            ShowPetDetails(pet);
        }
    }
}

public class PetInStoreViewModel : INotifyPropertyChanged
{
    public string? PetId { get; set; }
    public string? PetName { get; set; }
    public string? OwnerName { get; set; }
    public string? OwnerPhone { get; set; }
    public string? EmergencyContactName { get; set; }
    public string? EmergencyContactNumber { get; set; }
    public string? Breed { get; set; }
    public int Age { get; set; }
    public bool IsVaccinated { get; set; }
    public string? Notes { get; set; }

    /// <summary>
    /// Mapped directly from Pet.Type. Used by the category filter.
    /// Kept as a separate ViewModel property so Pet.Type changes don't
    /// require modifying any other part of the view.
    /// </summary>
    public string? PetType { get; set; }

    public string AgeText => Age == 1 ? "1 year" : $"{Age} years";
    public string VaccinationStatus => IsVaccinated ? "Yes" : "No";
    public bool HasNotes => !string.IsNullOrWhiteSpace(Notes);

#pragma warning disable CS0067 // Event never used
    public event PropertyChangedEventHandler? PropertyChanged;
#pragma warning restore CS0067
}
