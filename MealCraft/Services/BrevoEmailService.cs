using System.Net.Http.Json;

namespace MealCraft.Services;

public class BrevoEmailService : IEmailService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;

    public BrevoEmailService(
        HttpClient httpClient,
        IConfiguration configuration)
    {
        _httpClient = httpClient;
        _configuration = configuration;
    }

    public async Task SendEmailAsync(
        string toEmail,
        string subject,
        string htmlContent)
    {
        var apiKey = _configuration["Brevo:ApiKey"];
        var senderName = _configuration["Brevo:SenderName"];
        var senderEmail = _configuration["Brevo:SenderEmail"];

        if (string.IsNullOrWhiteSpace(apiKey) ||
            string.IsNullOrWhiteSpace(senderName) ||
            string.IsNullOrWhiteSpace(senderEmail))
        {
            throw new InvalidOperationException(
                "Brevo email configuration is missing.");
        }

        var emailData = new
        {
            sender = new
            {
                name = senderName,
                email = senderEmail
            },

            to = new[]
            {
                new
                {
                    email = toEmail
                }
            },

            subject = subject,
            htmlContent = htmlContent
        };

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "https://api.brevo.com/v3/smtp/email");

        request.Headers.Add("api-key", apiKey);

        request.Content = JsonContent.Create(emailData);

        using var response =
            await _httpClient.SendAsync(request);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"Brevo email request failed. " +
                $"Status code: {(int)response.StatusCode}");
        }
    }
}
