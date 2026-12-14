using System.Collections.ObjectModel;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SkinDiseaseApp;

public partial class MainPage : ContentPage
{
    // APNE LAPTOP KA IPv4 ADDRESS (ipconfig se) YAHAN DAALEIN
    private const string SERVER_BASE_URL = "http://10.50.239.61:8000";

    private readonly HttpClient _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(25) };
    private FileResult _selectedPhoto;
    private string _selectedMode = "lesion";
    private PredictionResponse _latestReport;
    private readonly ObservableCollection<ScanHistoryItem> _recentScans = new();

    public MainPage()
    {
        InitializeComponent();
        BindableLayout.SetItemsSource(HistoryList, _recentScans);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await CheckServerStatusAsync();
    }

    // 1. Server Connection Status Check (Green / Red Indicator)
    private async void OnCheckServerTapped(object sender, EventArgs e)
    {
        await CheckServerStatusAsync();
    }

    private async Task CheckServerStatusAsync()
    {
        StatusLabel.Text = "Checking...";
        StatusDot.Color = Color.FromArgb("#F59E0B");

        try
        {
            using var pingClient = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
            var response = await pingClient.GetAsync($"{SERVER_BASE_URL}/health");
            if (response.IsSuccessStatusCode)
            {
                StatusDot.Color = Color.FromArgb("#22C55E");
                StatusLabel.Text = "Server Online";
            }
            else
            {
                StatusDot.Color = Color.FromArgb("#EF4444");
                StatusLabel.Text = "Server Error";
            }
        }
        catch
        {
            StatusDot.Color = Color.FromArgb("#EF4444");
            StatusLabel.Text = "Offline (Tap)";
        }
    }

    // 2. Model Selection Buttons (Clinical Lesion vs Facial Skin)
    private void OnClinicalModeClicked(object sender, EventArgs e)
    {
        _selectedMode = "lesion";
        ClinicalBtn.BackgroundColor = Color.FromArgb("#0D9488");
        ClinicalBtn.TextColor = Colors.White;
        FacialBtn.BackgroundColor = Color.FromArgb("#E2E8F0");
        FacialBtn.TextColor = Color.FromArgb("#334155");
    }

    private void OnFacialModeClicked(object sender, EventArgs e)
    {
        _selectedMode = "facial";
        FacialBtn.BackgroundColor = Color.FromArgb("#0D9488");
        FacialBtn.TextColor = Colors.White;
        ClinicalBtn.BackgroundColor = Color.FromArgb("#E2E8F0");
        ClinicalBtn.TextColor = Color.FromArgb("#334155");
    }

    // 3. Camera se Live Photo Lena
    private async void OnCapturePhotoClicked(object sender, EventArgs e)
    {
        try
        {
            if (MediaPicker.Default.IsCaptureSupported)
            {
                var photo = await MediaPicker.Default.CapturePhotoAsync();
                if (photo != null)
                {
                    LoadSelectedImage(photo);
                }
            }
            else
            {
                await DisplayAlert("Camera Unavailable", "Camera capture is not supported on this device.", "OK");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Camera Error", $"Could not capture photo: {ex.Message}", "OK");
        }
    }

    // 4. Gallery se Photo Select Karna
    private async void OnPickPhotoClicked(object sender, EventArgs e)
    {
        try
        {
            var photo = await MediaPicker.Default.PickPhotoAsync();
            if (photo != null)
            {
                LoadSelectedImage(photo);
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Gallery Error", $"Could not pick photo: {ex.Message}", "OK");
        }
    }

    private void LoadSelectedImage(FileResult photo)
    {
        _selectedPhoto = photo;
        PreviewImage.Source = ImageSource.FromFile(photo.FullPath);
        PlaceholderLabel.IsVisible = false;
        ResultCard.IsVisible = false;
    }

    // 5. Photo aur Mode ko FastAPI Server par Bhejna
    private async void OnAnalyzeClicked(object sender, EventArgs e)
    {
        if (_selectedPhoto == null)
        {
            await DisplayAlert("No Image", "Please take a photo or select one from the gallery first.", "OK");
            return;
        }

        string modeParam = _selectedMode;

        AnalyzeButton.IsEnabled = false;
        LoadingBox.IsVisible = true;
        LoadingSpinner.IsRunning = true;

        try
        {
            using var stream = await _selectedPhoto.OpenReadAsync();
            using var content = new MultipartFormDataContent();
            content.Add(new StreamContent(stream), "file", "skin_scan.jpg");
            content.Add(new StringContent(modeParam), "mode");

            HttpResponseMessage response = await _httpClient.PostAsync($"{SERVER_BASE_URL}/analyze", content);

            if (!response.IsSuccessStatusCode)
            {
                string errDetails = await response.Content.ReadAsStringAsync();
                await DisplayAlert("Server Error", $"Status: {response.StatusCode}\nDetails: {errDetails}", "OK");
                return;
            }

            string jsonResponse = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<PredictionResponse>(jsonResponse);

            if (result != null)
            {
                _latestReport = result;
                DisplayDiagnosticReport(result, modeParam);
                await CheckServerStatusAsync();
            }
        }
        catch (Exception ex)
        {
            StatusDot.Color = Color.FromArgb("#EF4444");
            StatusLabel.Text = "Offline (Tap)";
            await DisplayAlert("Connection Failed",
                $"Could not reach FastAPI server at {SERVER_BASE_URL}.\n\nEnsure laptop Uvicorn server is running and both devices are on the same Wi-Fi.\n\nDetails: {ex.Message}",
                "OK");
        }
        finally
        {
            LoadingSpinner.IsRunning = false;
            LoadingBox.IsVisible = false;
            AnalyzeButton.IsEnabled = true;
        }
    }

    // 6. Complete Diagnostic Report UI par Render Karna
    private void DisplayDiagnosticReport(PredictionResponse result, string modeParam)
    {
        ConditionLabel.Text = result.Prediction;
        ConfidenceLabel.Text = $"Match: {result.Confidence}";
        SeverityLabel.Text = result.Severity;

        try
        {
            SeverityLabel.TextColor = Color.FromArgb(result.SeverityColor);
        }
        catch
        {
            SeverityLabel.TextColor = Color.FromArgb("#0F172A");
        }

        DescriptionLabel.Text = result.Description;
        PrecautionsLabel.Text = result.Precautions;

        BindableLayout.SetItemsSource(TopPredictionsList, result.TopPredictions);
        BindableLayout.SetItemsSource(RecommendationsList, result.Recommendations);

        AbcdeCard.IsVisible = (modeParam == "lesion");

        _recentScans.Insert(0, new ScanHistoryItem
        {
            Condition = result.Prediction,
            Confidence = result.Confidence,
            Timestamp = $"Scanned at {DateTime.Now:hh:mm tt} ({modeParam.ToUpper()} mode)"
        });
        if (_recentScans.Count > 5)
        {
            _recentScans.RemoveAt(_recentScans.Count - 1);
        }
        HistoryCard.IsVisible = true;
        ResultCard.IsVisible = true;
    }

    // 7. Screening Summary WhatsApp / Email par Share Karna
    private async void OnShareReportClicked(object sender, EventArgs e)
    {
        if (_latestReport == null) return;

        string recsText = string.Join("\n• ", _latestReport.Recommendations);
        string summary =
            $"🩺 *DermaAI Screening Summary*\n" +
            $"• *Condition:* {_latestReport.Prediction}\n" +
            $"• *Confidence:* {_latestReport.Confidence}\n" +
            $"• *Risk Level:* {_latestReport.Severity}\n\n" +
            $"✅ *Recommendations:*\n• {recsText}\n\n" +
            $"⚠️ *Precaution:* {_latestReport.Precautions}\n\n" +
            $"_Note: Preliminary AI screening prototype for educational use only._";

        await Share.Default.RequestAsync(new ShareTextRequest
        {
            Title = "DermaAI Screening Report",
            Text = summary
        });
    }

    // 8. Google Maps par Nearby Dermatologist Search Karna
    private async void OnFindDoctorClicked(object sender, EventArgs e)
    {
        try
        {
            var uri = new Uri("https://www.google.com/maps/search/dermatologist+near+me");
            await Launcher.Default.OpenAsync(uri);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Maps Error", $"Could not open maps: {ex.Message}", "OK");
        }
    }
}

public class PredictionResponse
{
    [JsonPropertyName("prediction")]
    public string Prediction { get; set; }

    [JsonPropertyName("confidence")]
    public string Confidence { get; set; }

    [JsonPropertyName("severity")]
    public string Severity { get; set; }

    [JsonPropertyName("severity_color")]
    public string SeverityColor { get; set; }

    [JsonPropertyName("description")]
    public string Description { get; set; }

    [JsonPropertyName("recommendations")]
    public List<string> Recommendations { get; set; }

    [JsonPropertyName("precautions")]
    public string Precautions { get; set; }

    [JsonPropertyName("top_predictions")]
    public List<TopPredictionItem> TopPredictions { get; set; }
}

public class TopPredictionItem
{
    [JsonPropertyName("name")]
    public string Name { get; set; }

    [JsonPropertyName("score")]
    public string Score { get; set; }
}

public class ScanHistoryItem
{
    public string Condition { get; set; }
    public string Confidence { get; set; }
    public string Timestamp { get; set; }
}