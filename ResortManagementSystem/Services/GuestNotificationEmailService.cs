using System.Net;
using System.Net.Mail;
using ResortManagementSystem.DataAccess;
using ResortManagementSystem.Models;

namespace ResortManagementSystem.Services;

public sealed class GuestNotificationEmailService
{
    private readonly EmailSettingsService _settingsService = new();

    public async Task<int> ProcessPendingAsync(CancellationToken cancellationToken = default)
    {
        EmailSettings settings = _settingsService.Load();
        string password = _settingsService.GetPlainPassword(settings);
        if (!settings.IsConfigured) return 0;

        RecoverStaleClaims();
        List<OutboxItem> pending = LoadPending(10);
        int sent = 0;

        foreach (OutboxItem item in pending)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!TryClaim(item.Id)) continue;

            try
            {
                await SendAsync(settings, password, item.RecipientEmail, item.Subject, item.Body);
                MarkSent(item.Id);
                sent++;
            }
            catch (Exception ex)
            {
                MarkRetry(item.Id, ex.Message, item.AttemptCount + 1);
            }
        }

        return sent;
    }

    public async Task SendTestAsync(EmailSettings settings, string plainPassword, string recipient)
    {
        Validate(settings, plainPassword, recipient);
        await SendAsync(
            settings,
            plainPassword,
            recipient,
            "Resort Management System email test",
            "Your guest notification email settings are working.");
    }

    public static void Validate(EmailSettings settings, string plainPassword, string recipient)
    {
        if (string.IsNullOrWhiteSpace(settings.Host)) throw new InvalidOperationException("SMTP host is required.");
        if (settings.Port is < 1 or > 65535) throw new InvalidOperationException("SMTP port must be from 1 to 65535.");
        if (string.IsNullOrWhiteSpace(settings.FromEmail)) throw new InvalidOperationException("From email is required.");
        if (string.IsNullOrWhiteSpace(recipient)) throw new InvalidOperationException("Test recipient email is required.");
        if (!string.IsNullOrWhiteSpace(settings.Username) && string.IsNullOrEmpty(plainPassword))
            throw new InvalidOperationException("SMTP password is required when a username is provided.");
    }

    private static async Task SendAsync(
        EmailSettings settings,
        string password,
        string recipient,
        string subject,
        string body)
    {
        using SmtpClient client = new(settings.Host, settings.Port)
        {
            EnableSsl = settings.EnableSsl,
            DeliveryMethod = SmtpDeliveryMethod.Network,
            UseDefaultCredentials = false,
            Credentials = string.IsNullOrWhiteSpace(settings.Username)
                ? null
                : new NetworkCredential(settings.Username, password),
            Timeout = 15000
        };

        using MailMessage message = new()
        {
            From = new MailAddress(settings.FromEmail, settings.FromName),
            Subject = subject,
            Body = body,
            IsBodyHtml = false
        };
        message.To.Add(recipient);
        await client.SendMailAsync(message);
    }

    private static List<OutboxItem> LoadPending(int limit)
    {
        List<OutboxItem> rows = [];
        string connectionString = new DatabaseService().ConnectionString;
        using AppDbConnection connection = new(connectionString);
        connection.Open();
        using AppDbCommand command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT Id, RecipientEmail, Subject, Body, AttemptCount
            FROM NotificationOutbox
            WHERE Status IN ('Pending', 'Retry')
              AND NextAttemptAt <= $now
            ORDER BY CreatedAt, Id
            LIMIT $limit;
            """;
        command.Parameters.AddWithValue("$now", UtcText(DateTime.UtcNow));
        command.Parameters.AddWithValue("$limit", limit);
        using AppDbDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            rows.Add(new OutboxItem(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetInt32(4)));
        }
        return rows;
    }

    private static bool TryClaim(int id)
    {
        string connectionString = new DatabaseService().ConnectionString;
        using AppDbConnection connection = new(connectionString);
        connection.Open();
        using AppDbCommand command = connection.CreateCommand();
        command.CommandText =
            """
            UPDATE NotificationOutbox
            SET Status = 'Sending', AttemptCount = AttemptCount + 1,
                NextAttemptAt = $claimUntil, LastError = ''
            WHERE Id = $id AND Status IN ('Pending', 'Retry');
            """;
        command.Parameters.AddWithValue("$claimUntil", UtcText(DateTime.UtcNow.AddMinutes(5)));
        command.Parameters.AddWithValue("$id", id);
        return command.ExecuteNonQuery() == 1;
    }

    private static void RecoverStaleClaims()
    {
        string connectionString = new DatabaseService().ConnectionString;
        using AppDbConnection connection = new(connectionString);
        connection.Open();
        using AppDbCommand command = connection.CreateCommand();
        command.CommandText =
            """
            UPDATE NotificationOutbox
            SET Status = 'Retry', LastError = 'Previous send attempt was interrupted.'
            WHERE Status = 'Sending' AND NextAttemptAt <= $now;
            """;
        command.Parameters.AddWithValue("$now", UtcText(DateTime.UtcNow));
        command.ExecuteNonQuery();
    }

    private static void MarkSent(int id)
    {
        string connectionString = new DatabaseService().ConnectionString;
        using AppDbConnection connection = new(connectionString);
        connection.Open();
        using AppDbCommand command = connection.CreateCommand();
        command.CommandText =
            "UPDATE NotificationOutbox SET Status = 'Sent', SentAt = $sentAt, LastError = '' WHERE Id = $id;";
        command.Parameters.AddWithValue("$sentAt", UtcText(DateTime.UtcNow));
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
    }

    private static void MarkRetry(int id, string error, int attempts)
    {
        int delayMinutes = Math.Min(60, Math.Max(5, attempts * 5));
        string connectionString = new DatabaseService().ConnectionString;
        using AppDbConnection connection = new(connectionString);
        connection.Open();
        using AppDbCommand command = connection.CreateCommand();
        command.CommandText =
            """
            UPDATE NotificationOutbox
            SET Status = 'Retry', NextAttemptAt = $nextAttemptAt, LastError = $lastError
            WHERE Id = $id;
            """;
        command.Parameters.AddWithValue("$nextAttemptAt", UtcText(DateTime.UtcNow.AddMinutes(delayMinutes)));
        command.Parameters.AddWithValue("$lastError", InputSanitizer.SingleLine(error, 1000));
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
    }

    private static string UtcText(DateTime value) => value.ToString("yyyy-MM-dd HH:mm:ss");

    private sealed record OutboxItem(
        int Id,
        string RecipientEmail,
        string Subject,
        string Body,
        int AttemptCount);
}
