using System.Text;
using System.Text.Json;
using PawApp.Shared;
using PawApp.Shared.Interfaces;
using PawApp.Shared.Models;

namespace PawApp.Services;

public class PetService : IPetService
{
    private readonly HttpClient _httpClient;
    private readonly FirebaseContext _firebaseContext;

    public PetService(FirebaseContext firebaseContext)
    {
        _httpClient = new HttpClient();
        _firebaseContext = firebaseContext;
    }

    public async Task<bool> AddPetAsync(Pet pet)
    {
        try
        {
            pet.Id      = Guid.NewGuid().ToString();
            pet.OwnerId = _firebaseContext.UserId;

            var fields = new Dictionary<string, object?>
            {
                ["id"]      = pet.Id,
                ["ownerId"] = pet.OwnerId,
                ["name"]    = pet.Name,
                ["type"]    = pet.Type,
                ["breed"]   = pet.Breed,
                ["age"]     = pet.Age,
                ["sex"]     = pet.Sex,
                ["size"]    = pet.Size,
                ["isVaccinated"] = pet.IsVaccinated,
                ["imageUrl"] = pet.ImageUrl,
                ["notes"]   = pet.Notes
            };

            var body = JsonSerializer.Serialize(FirestoreHelper.ToFirestoreFields(fields));
            var content = new StringContent(body, Encoding.UTF8, "application/json");

            // Firestore: PATCH /pets/{petId}  (creates or overwrites)
            var request = new HttpRequestMessage(HttpMethod.Patch, $"{FirebaseConfig.FirestoreBaseUrl}/pets/{pet.Id}");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _firebaseContext.IdToken);
            request.Content = content;

            var response = await _httpClient.SendAsync(request);

            return response.IsSuccessStatusCode;
        }
        catch { return false; }
    }

    public async Task<List<Pet>> GetPetsByOwnerAsync(string ownerId)
    {
        try
        {
            // Firestore structured query to filter by ownerId
            var query = new
            {
                structuredQuery = new
                {
                    from = new[] { new { collectionId = "pets" } },
                    where = new
                    {
                        fieldFilter = new
                        {
                            field = new { fieldPath = "ownerId" },
                            op = "EQUAL",
                            value = new { stringValue = ownerId }
                        }
                    }
                }
            };

            var body = JsonSerializer.Serialize(query);
            var content = new StringContent(body, Encoding.UTF8, "application/json");

            var request = new HttpRequestMessage(HttpMethod.Post, $"https://firestore.googleapis.com/v1/projects/{FirebaseConfig.ProjectId}/databases/(default)/documents:runQuery");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _firebaseContext.IdToken);
            request.Content = content;

            var response = await _httpClient.SendAsync(request);

            if (!response.IsSuccessStatusCode) return new List<Pet>();

            var json = await response.Content.ReadAsStringAsync();
            var docs = JsonDocument.Parse(json).RootElement;

            var pets = new List<Pet>();
            foreach (var item in docs.EnumerateArray())
            {
                if (!item.TryGetProperty("document", out var doc)) continue;
                if (!doc.TryGetProperty("fields", out var f)) continue;

                pets.Add(new Pet
                {
                    Id      = FirestoreHelper.GetString(f, "id"),
                    OwnerId = FirestoreHelper.GetString(f, "ownerId"),
                    Name    = FirestoreHelper.GetString(f, "name"),
                    Type    = FirestoreHelper.GetString(f, "type"),
                    Breed   = FirestoreHelper.GetString(f, "breed"),
                    Age     = FirestoreHelper.GetInt(f, "age"),
                    Sex     = FirestoreHelper.GetString(f, "sex"),
                    Size    = FirestoreHelper.GetString(f, "size"),
                    IsVaccinated = FirestoreHelper.GetBool(f, "isVaccinated"),
                    ImageUrl = FirestoreHelper.GetString(f, "imageUrl"),
                    Notes   = FirestoreHelper.GetString(f, "notes")
                });
            }
            return pets;
        }
        catch { return new List<Pet>(); }
    }

    public async Task<Pet?> GetPetByIdAsync(string petId)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, $"{FirebaseConfig.FirestoreBaseUrl}/pets/{petId}");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _firebaseContext.IdToken);

            var response = await _httpClient.SendAsync(request);

            if (!response.IsSuccessStatusCode) return null;

            var json = await response.Content.ReadAsStringAsync();
            var doc = JsonDocument.Parse(json).RootElement;

            if (!doc.TryGetProperty("fields", out var f)) return null;

            return new Pet
            {
                Id      = FirestoreHelper.GetString(f, "id"),
                OwnerId = FirestoreHelper.GetString(f, "ownerId"),
                Name    = FirestoreHelper.GetString(f, "name"),
                Type    = FirestoreHelper.GetString(f, "type"),
                Breed   = FirestoreHelper.GetString(f, "breed"),
                Age     = FirestoreHelper.GetInt(f, "age"),
                Sex     = FirestoreHelper.GetString(f, "sex"),
                Size    = FirestoreHelper.GetString(f, "size"),
                IsVaccinated = FirestoreHelper.GetBool(f, "isVaccinated"),
                ImageUrl = FirestoreHelper.GetString(f, "imageUrl"),
                Notes   = FirestoreHelper.GetString(f, "notes")
            };
        }
        catch { return null; }
    }
}
