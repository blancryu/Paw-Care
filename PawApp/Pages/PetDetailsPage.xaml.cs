using PawApp.Shared.Models;

namespace PawApp.Pages;

public partial class PetDetailsPage : ContentPage
{
    public PetDetailsPage(Pet pet)
    {
        InitializeComponent();
        LoadPetDetails(pet);
    }

    private void LoadPetDetails(Pet pet)
    {
        // Header
        PetNameLabel.Text = pet.Name ?? "Unknown";
        PetTypeLabel.Text = pet.Type ?? "Pet";

        // Basic details
        BreedLabel.Text = pet.Breed ?? "Not specified";
        AgeLabel.Text = $"{pet.Age} year{(pet.Age != 1 ? "s" : "")} old";
        SexLabel.Text = pet.Sex ?? "Not specified";
        SizeLabel.Text = pet.Size ?? "Not specified";

        // Vaccination status
        if (pet.IsVaccinated)
        {
            VaccinationIcon.Text = "✅";
            VaccinationLabel.Text = "Vaccinated";
        }
        else
        {
            VaccinationIcon.Text = "⚠️";
            VaccinationLabel.Text = "Not vaccinated";
        }

        // Special care notes (only show if there are notes)
        if (!string.IsNullOrWhiteSpace(pet.Notes))
        {
            NotesLabel.Text = pet.Notes;
            NotesSection.IsVisible = true;
        }
    }
}
