namespace PawApp.Shared.Models;

public class Pet
{
    public string? Id { get; set; }
    public string? OwnerId { get; set; }
    public string? Name { get; set; }
    public string? Type { get; set; }
    public string? Breed { get; set; }
    public int Age { get; set; }
    public string? Notes { get; set; }
    public string? Sex { get; set; }
    public string? Size { get; set; }
    public bool IsVaccinated { get; set; }
    public string? ImageUrl { get; set; }
}
