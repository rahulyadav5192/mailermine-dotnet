namespace MailerMine.Examples;

/// <summary>Handles each error type the SDK throws.</summary>
public static class ErrorsExample
{
    public static async Task RunAsync(MailerMineClient client, TextWriter output)
    {
        try
        {
            await client.Emails.SendAsync(new SendEmailRequest { From = "hello@acme.com", To = ["user@example.com"], Subject = "Hi", Text = "Hi" });
            output.WriteLine("Sent");
        }
        catch (ValidationException ex)
        {
            foreach (var (field, messages) in ex.Errors)
            {
                output.WriteLine($"{field}: {string.Join("; ", messages)}");
            }
        }
        catch (MissingScopeException ex)
        {
            output.WriteLine($"The API key needs: {string.Join(", ", ex.MissingScopes)}");
        }
        catch (RateLimitException ex)
        {
            output.WriteLine($"Rate limited; retry in {ex.RetryAfter ?? ex.RateLimit?.SecondsUntilReset ?? 1}s");
        }
        catch (AuthenticationException)
        {
            output.WriteLine("Check MAILERMINE_API_KEY");
        }
        catch (MailerMineException ex) when (ex.StatusCode == 0)
        {
            output.WriteLine($"Network problem: {ex.Message}");
        }
        catch (MailerMineException ex)
        {
            output.WriteLine($"API error {ex.StatusCode}: {ex.Message} (retryable: {ex.IsRetryable})");
        }
    }
}
