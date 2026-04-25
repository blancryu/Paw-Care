using PawApp.Shared.Models;

namespace PawApp.Shared.Interfaces;

public interface IPetService
{
    Task<bool> AddPetAsync(Pet pet);
    Task<List<Pet>> GetPetsByOwnerAsync(string ownerId);
    Task<Pet?> GetPetByIdAsync(string petId);
}
