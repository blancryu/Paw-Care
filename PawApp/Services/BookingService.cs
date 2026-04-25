using System.Text;
using System.Text.Json;
using PawApp.Shared;
using PawApp.Shared.Interfaces;
using PawApp.Shared.Models;

namespace PawApp.Services;

public class BookingService : IBookingService
{
    private readonly HttpClient _httpClient;
    private readonly FirebaseContext _firebaseContext;

    public BookingService(FirebaseContext firebaseContext)
    {
        _httpClient = new HttpClient();
        _firebaseContext = firebaseContext;
    }

    public async Task<bool> CreateBookingAsync(Booking booking)
    {
        try
        {
            booking.Id      = Guid.NewGuid().ToString();
            booking.OwnerId = _firebaseContext.UserId;

            var fields = new Dictionary<string, object?>
            {
                ["id"]              = booking.Id,
                ["ownerId"]         = booking.OwnerId,
                ["petId"]           = booking.PetId,
                ["petName"]         = booking.PetName,
                ["startDate"]       = booking.StartDate,
                ["dropOffTime"]     = booking.DropOffTime.ToString(),
                ["hours"]           = booking.Hours,
                ["costPerHour"]     = booking.CostPerHour,
                ["totalCost"]       = booking.TotalCost,
                ["status"]          = booking.Status,
                ["actualStartTime"] = booking.ActualStartTime,
                ["expectedEndTime"] = booking.ExpectedEndTime,
                ["isPaused"]        = booking.IsPaused,
                ["pausedAt"]        = booking.PausedAt,
                ["requestType"]     = booking.RequestType ?? "NewStay",
                ["parentBookingId"] = booking.ParentBookingId,
                ["reason"]          = booking.Reason
            };

            var body = JsonSerializer.Serialize(FirestoreHelper.ToFirestoreFields(fields));
            var content = new StringContent(body, Encoding.UTF8, "application/json");

            var request = new HttpRequestMessage(HttpMethod.Patch, $"{FirebaseConfig.FirestoreBaseUrl}/bookings/{booking.Id}");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _firebaseContext.IdToken);
            request.Content = content;

            var response = await _httpClient.SendAsync(request);

            return response.IsSuccessStatusCode;
        }
        catch { return false; }
    }

    public async Task<List<Booking>> GetBookingsByOwnerAsync(string ownerId)
    {
        try
        {
            var query = new
            {
                structuredQuery = new
                {
                    from = new[] { new { collectionId = "bookings" } },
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

            if (!response.IsSuccessStatusCode) return new List<Booking>();

            var json = await response.Content.ReadAsStringAsync();
            var docs = JsonDocument.Parse(json).RootElement;

            var bookings = new List<Booking>();
            foreach (var item in docs.EnumerateArray())
            {
                if (!item.TryGetProperty("document", out var doc)) continue;
                if (!doc.TryGetProperty("fields", out var f)) continue;

                bookings.Add(new Booking
                {
                    Id              = FirestoreHelper.GetString(f, "id"),
                    OwnerId         = FirestoreHelper.GetString(f, "ownerId"),
                    PetId           = FirestoreHelper.GetString(f, "petId"),
                    PetName         = FirestoreHelper.GetString(f, "petName"),
                    StartDate       = FirestoreHelper.GetDateTime(f, "startDate"),
                    DropOffTime     = TimeSpan.Parse(FirestoreHelper.GetString(f, "dropOffTime") ?? "00:00:00"),
                    Hours           = FirestoreHelper.GetInt(f, "hours"),
                    CostPerHour     = FirestoreHelper.GetDecimal(f, "costPerHour"),
                    TotalCost       = FirestoreHelper.GetDecimal(f, "totalCost"),
                    Status          = FirestoreHelper.GetString(f, "status"),
                    ActualStartTime = FirestoreHelper.GetDateTimeNullable(f, "actualStartTime"),
                    ExpectedEndTime = FirestoreHelper.GetDateTimeNullable(f, "expectedEndTime"),
                    IsPaused        = FirestoreHelper.GetBool(f, "isPaused"),
                    PausedAt        = FirestoreHelper.GetDateTimeNullable(f, "pausedAt"),
                    RequestType     = FirestoreHelper.GetString(f, "requestType") ?? "NewStay",
                    ParentBookingId = FirestoreHelper.GetString(f, "parentBookingId"),
                    Reason          = FirestoreHelper.GetString(f, "reason")
                });
            }
            return bookings;
        }
        catch { return new List<Booking>(); }
    }

    public async Task<List<Booking>> GetAllBookingsAsync()
    {
        try
        {
            // Simple GET to the collection returns all documents
            var request = new HttpRequestMessage(HttpMethod.Get, $"{FirebaseConfig.FirestoreBaseUrl}/bookings");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _firebaseContext.IdToken);
            var response = await _httpClient.SendAsync(request);

            if (!response.IsSuccessStatusCode) return new List<Booking>();

            var json = await response.Content.ReadAsStringAsync();
            var doc = JsonDocument.Parse(json).RootElement;

            if (!doc.TryGetProperty("documents", out var docs))
                return new List<Booking>();

            var bookings = new List<Booking>();
            foreach (var item in docs.EnumerateArray())
            {
                // Get document ID from the 'name' field (e.g., "projects/xxx/bookings/abc123")
                string docId = "";
                if (item.TryGetProperty("name", out var nameProp))
                {
                    var nameStr = nameProp.GetString() ?? "";
                    docId = FirestoreHelper.IdFromName(nameStr);
                }

                if (!item.TryGetProperty("fields", out var f)) continue;

                bookings.Add(new Booking
                {
                    Id              = docId,  // Use ID from name path, not fields
                    OwnerId         = FirestoreHelper.GetString(f, "ownerId"),
                    PetId           = FirestoreHelper.GetString(f, "petId"),
                    PetName         = FirestoreHelper.GetString(f, "petName"),
                    StartDate       = FirestoreHelper.GetDateTime(f, "startDate"),
                    DropOffTime     = TimeSpan.Parse(FirestoreHelper.GetString(f, "dropOffTime") ?? "00:00:00"),
                    Hours           = FirestoreHelper.GetInt(f, "hours"),
                    CostPerHour     = FirestoreHelper.GetDecimal(f, "costPerHour"),
                    TotalCost       = FirestoreHelper.GetDecimal(f, "totalCost"),
                    Status          = FirestoreHelper.GetString(f, "status"),
                    ActualStartTime = FirestoreHelper.GetDateTimeNullable(f, "actualStartTime"),
                    ExpectedEndTime = FirestoreHelper.GetDateTimeNullable(f, "expectedEndTime"),
                    IsPaused        = FirestoreHelper.GetBool(f, "isPaused"),
                    PausedAt        = FirestoreHelper.GetDateTimeNullable(f, "pausedAt"),
                    RequestType     = FirestoreHelper.GetString(f, "requestType") ?? "NewStay",
                    ParentBookingId = FirestoreHelper.GetString(f, "parentBookingId"),
                    Reason          = FirestoreHelper.GetString(f, "reason")
                });
            }
            return bookings;
        }
        catch { return new List<Booking>(); }
    }

    public async Task<bool> UpdateBookingStatusAsync(string bookingId, string newStatus)
    {
        try
        {
            var fields = new Dictionary<string, object?>
            {
                ["status"] = newStatus
            };

            var body = JsonSerializer.Serialize(FirestoreHelper.ToFirestoreFields(fields));
            var content = new StringContent(body, Encoding.UTF8, "application/json");

            // PATCH with updateMask so we only overwrite 'status', leaving the rest intact
            var request = new HttpRequestMessage(HttpMethod.Patch, $"{FirebaseConfig.FirestoreBaseUrl}/bookings/{bookingId}?updateMask.fieldPaths=status");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _firebaseContext.IdToken);
            request.Content = content;

            var response = await _httpClient.SendAsync(request);

            return response.IsSuccessStatusCode;
        }
        catch { return false; }
    }

    public async Task<bool> HasPendingExtensionAsync(string parentBookingId)
    {
        try
        {
            // Query for pending extension requests with matching parentBookingId
            var query = new
            {
                structuredQuery = new
                {
                    from = new[] { new { collectionId = "bookings" } },
                    where = new
                    {
                        compositeFilter = new
                        {
                            op = "AND",
                            filters = new[]
                            {
                                new
                                {
                                    fieldFilter = new
                                    {
                                        field = new { fieldPath = "parentBookingId" },
                                        op = "EQUAL",
                                        value = new { stringValue = parentBookingId }
                                    }
                                },
                                new
                                {
                                    fieldFilter = new
                                    {
                                        field = new { fieldPath = "status" },
                                        op = "EQUAL",
                                        value = new { stringValue = "Pending" }
                                    }
                                },
                                new
                                {
                                    fieldFilter = new
                                    {
                                        field = new { fieldPath = "requestType" },
                                        op = "EQUAL",
                                        value = new { stringValue = "Extension" }
                                    }
                                }
                            }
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

            if (!response.IsSuccessStatusCode) return false;

            var json = await response.Content.ReadAsStringAsync();
            var docs = JsonDocument.Parse(json).RootElement;

            // If any documents are returned, there's a pending extension
            foreach (var item in docs.EnumerateArray())
            {
                if (item.TryGetProperty("document", out _))
                {
                    return true; // Found at least one pending extension
                }
            }
            return false;
        }
        catch { return false; }
    }

    public async Task<bool> StartStayAsync(string bookingId, DateTime actualStartTime, DateTime expectedEndTime)
    {
        try
        {
            var fields = new Dictionary<string, object?>
            {
                ["actualStartTime"] = actualStartTime,
                ["expectedEndTime"] = expectedEndTime,
                ["status"] = "Ongoing",
                ["isPaused"] = false,
                ["pausedAt"] = null
            };

            var body = JsonSerializer.Serialize(FirestoreHelper.ToFirestoreFields(fields));
            var content = new StringContent(body, Encoding.UTF8, "application/json");

            var mask = "updateMask.fieldPaths=actualStartTime&updateMask.fieldPaths=expectedEndTime&updateMask.fieldPaths=status&updateMask.fieldPaths=isPaused&updateMask.fieldPaths=pausedAt";
            var request = new HttpRequestMessage(HttpMethod.Patch, $"{FirebaseConfig.FirestoreBaseUrl}/bookings/{bookingId}?{mask}");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _firebaseContext.IdToken);
            request.Content = content;

            var response = await _httpClient.SendAsync(request);
            return response.IsSuccessStatusCode;
        }
        catch { return false; }
    }

    public async Task<bool> PauseStayAsync(string bookingId, DateTime pausedAt)
    {
        try
        {
            var fields = new Dictionary<string, object?>
            {
                ["isPaused"] = true,
                ["pausedAt"] = pausedAt
            };

            var body = JsonSerializer.Serialize(FirestoreHelper.ToFirestoreFields(fields));
            var content = new StringContent(body, Encoding.UTF8, "application/json");

            var mask = "updateMask.fieldPaths=isPaused&updateMask.fieldPaths=pausedAt";
            var request = new HttpRequestMessage(HttpMethod.Patch, $"{FirebaseConfig.FirestoreBaseUrl}/bookings/{bookingId}?{mask}");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _firebaseContext.IdToken);
            request.Content = content;

            var response = await _httpClient.SendAsync(request);
            return response.IsSuccessStatusCode;
        }
        catch { return false; }
    }

    public async Task<bool> ResumeStayAsync(string bookingId, DateTime resumedAt)
    {
        try
        {
            // First get the current booking to get pausedAt and expectedEndTime
            var bookings = await GetAllBookingsAsync();
            var booking = bookings.FirstOrDefault(b => b.Id == bookingId);
            if (booking == null || !booking.PausedAt.HasValue || !booking.ExpectedEndTime.HasValue) return false;

            // Calculate pause duration
            var pauseDuration = resumedAt - booking.PausedAt.Value;
            var newExpectedEndTime = booking.ExpectedEndTime.Value + pauseDuration;

            var fields = new Dictionary<string, object?>
            {
                ["isPaused"] = false,
                ["pausedAt"] = null,
                ["expectedEndTime"] = newExpectedEndTime
            };

            var body = JsonSerializer.Serialize(FirestoreHelper.ToFirestoreFields(fields));
            var content = new StringContent(body, Encoding.UTF8, "application/json");

            var mask = "updateMask.fieldPaths=isPaused&updateMask.fieldPaths=pausedAt&updateMask.fieldPaths=expectedEndTime";
            var request = new HttpRequestMessage(HttpMethod.Patch, $"{FirebaseConfig.FirestoreBaseUrl}/bookings/{bookingId}?{mask}");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _firebaseContext.IdToken);
            request.Content = content;

            var response = await _httpClient.SendAsync(request);
            return response.IsSuccessStatusCode;
        }
        catch { return false; }
    }

    public async Task<bool> ExtendStayAsync(string bookingId, int additionalHours, bool createBillingRecord = false)
    {
        try
        {
            // First get the current booking to get expectedEndTime
            var bookings = await GetAllBookingsAsync();
            var booking = bookings.FirstOrDefault(b => b.Id == bookingId);
            if (booking == null || !booking.ExpectedEndTime.HasValue) return false;

            // Add hours to expected end time
            var newExpectedEndTime = booking.ExpectedEndTime.Value.AddHours(additionalHours);

            var fields = new Dictionary<string, object?>
            {
                ["expectedEndTime"] = newExpectedEndTime
            };

            var body = JsonSerializer.Serialize(FirestoreHelper.ToFirestoreFields(fields));
            var content = new StringContent(body, Encoding.UTF8, "application/json");

            var request = new HttpRequestMessage(HttpMethod.Patch, $"{FirebaseConfig.FirestoreBaseUrl}/bookings/{bookingId}?updateMask.fieldPaths=expectedEndTime");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _firebaseContext.IdToken);
            request.Content = content;

            var response = await _httpClient.SendAsync(request);
            
            if (response.IsSuccessStatusCode && createBillingRecord)
            {
                // Spawn a child booking to ensure there's a paper trail for the receipt
                var extensionBooking = new Booking
                {
                    RequestType     = "Extension",
                    ParentBookingId = booking.Id,
                    OwnerId         = booking.OwnerId,
                    PetId           = booking.PetId,
                    PetName         = booking.PetName,
                    Hours           = additionalHours,
                    Reason          = "Admin Overtime Penalty",
                    CostPerHour     = booking.CostPerHour,
                    TotalCost       = booking.CostPerHour * additionalHours,
                    StartDate       = DateTime.UtcNow,
                    DropOffTime     = TimeSpan.Zero,
                    Status          = "Approved"
                };
                
                // Fire and forget or await it depending on how critical. We should await it to be safe.
                await CreateBookingAsync(extensionBooking);
            }

            return response.IsSuccessStatusCode;
        }
        catch { return false; }
    }

    public async Task<bool> DeleteBookingAsync(string bookingId)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Delete, $"{FirebaseConfig.FirestoreBaseUrl}/bookings/{bookingId}");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _firebaseContext.IdToken);

            var response = await _httpClient.SendAsync(request);
            return response.IsSuccessStatusCode;
        }
        catch { return false; }
    }
}
