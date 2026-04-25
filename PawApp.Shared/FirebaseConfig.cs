namespace PawApp.Shared;

public static class FirebaseConfig
{
    // Firebase Console → Project Settings → Web API Key
    public const string ApiKey = "AIzaSyCewmitUBuyqz-KNTCq1WnNc3wKK4CcQCA";

    // Firebase project ID
    public const string ProjectId = "pawsn-care";

    // Firestore REST base URL
    public const string FirestoreBaseUrl =
        $"https://firestore.googleapis.com/v1/projects/{ProjectId}/databases/(default)/documents";
}
