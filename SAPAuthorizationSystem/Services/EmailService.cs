using System.Net;
using System.Text;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using SAPAuthorizationSystem.Configuration;
using SAPAuthorizationSystem.Constants;
using SAPAuthorizationSystem.Services.Interfaces;
using SAPAuthorizationSystem.ViewModels;

namespace SAPAuthorizationSystem.Services;

public class EmailService : IEmailService
{
    private readonly EmailSettings _settings;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IOptions<EmailSettings> settings, ILogger<EmailService> logger)
    {
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task<bool> SendAsync(
        string to,
        IReadOnlyCollection<string> cc,
        string subject,
        string htmlBody,
        CancellationToken cancellationToken = default)
    {
        if (!_settings.Enabled ||
            string.IsNullOrWhiteSpace(_settings.SmtpHost) ||
            string.IsNullOrWhiteSpace(_settings.SenderAddress) ||
            string.IsNullOrWhiteSpace(to))
        {
            _logger.LogWarning(
                "Email notification skipped because SMTP is disabled or not fully configured. Subject: {Subject}",
                subject);
            return false;
        }

        try
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(_settings.SenderDisplayName, _settings.SenderAddress));
            message.To.Add(MailboxAddress.Parse(to.Trim()));

            foreach (var ccAddress in cc.Where(a => !string.IsNullOrWhiteSpace(a)).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (!string.Equals(ccAddress.Trim(), to.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    message.Cc.Add(MailboxAddress.Parse(ccAddress.Trim()));
                }
            }

            message.Subject = subject;
            message.Body = new BodyBuilder { HtmlBody = htmlBody }.ToMessageBody();

            using var client = new SmtpClient();
            var socketOptions = _settings.UseStartTls ? SecureSocketOptions.StartTls : SecureSocketOptions.Auto;
            await client.ConnectAsync(_settings.SmtpHost, _settings.SmtpPort, socketOptions, cancellationToken);

            if (!string.IsNullOrWhiteSpace(_settings.SmtpUsername) && !string.IsNullOrWhiteSpace(_settings.SmtpPassword))
            {
                await client.AuthenticateAsync(_settings.SmtpUsername, _settings.SmtpPassword, cancellationToken);
            }

            await client.SendAsync(message, cancellationToken);
            await client.DisconnectAsync(true, cancellationToken);

            _logger.LogInformation("Email sent successfully. Subject: {Subject}", subject);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Email delivery failed. Subject: {Subject}", subject);
            return false;
        }
    }

    public Task<bool> SendRequestSubmittedAsync(
        RequestDetailsViewModel request,
        string powerUserEmail,
        string hodEmail,
        CancellationToken cancellationToken = default)
    {
        var subject = $"[Shakti] SAP Authorization Request #{request.RequestID} - Pending Power User Approval";
        var body = BuildEmailHtml(
            "New SAP Authorization Request Submitted",
            "A new SAP authorization request requires your review and verification.",
            request,
            null);

        var cc = new[] { request.EmployeeEmail, hodEmail }
            .Where(e => !string.IsNullOrWhiteSpace(e))
            .ToArray();

        return SendAsync(powerUserEmail, cc, subject, body, cancellationToken);
    }

    public Task<bool> SendPowerUserApprovedAsync(
        RequestDetailsViewModel request,
        string hodEmail,
        CancellationToken cancellationToken = default)
    {
        var subject = $"[Shakti] SAP Authorization Request #{request.RequestID} - Pending HOD Approval";
        var puComments = request.Timeline.FirstOrDefault(t => t.ApproverRole == ApproverRoles.PowerUser)?.Comments;
        var body = BuildEmailHtml(
            "Request Verified by Power User",
            "The following SAP authorization request has been approved by the Power User and is awaiting your final HOD decision.",
            request,
            puComments);

        var cc = new[] { request.EmployeeEmail }.Where(e => !string.IsNullOrWhiteSpace(e)).ToArray();
        return SendAsync(hodEmail, cc, subject, body, cancellationToken);
    }

    public Task<bool> SendRejectedAsync(
        RequestDetailsViewModel request,
        string rejectedByRole,
        string? comments,
        CancellationToken cancellationToken = default)
    {
        var roleLabel = rejectedByRole == ApproverRoles.PowerUser ? "Power User" : "HOD";
        var subject = $"[Shakti] SAP Authorization Request #{request.RequestID} - Rejected by {roleLabel}";
        var body = BuildEmailHtml(
            $"Request Rejected by {roleLabel}",
            $"Your SAP authorization request has been rejected by the assigned {roleLabel}.",
            request,
            comments);

        return SendAsync(request.EmployeeEmail, Array.Empty<string>(), subject, body, cancellationToken);
    }

    public Task<bool> SendFinalApprovedAsync(
        RequestDetailsViewModel request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_settings.FinalApprovalRecipient))
        {
            _logger.LogWarning("Final approval recipient is not configured; email skipped for RequestID {RequestId}.", request.RequestID);
            return Task.FromResult(false);
        }

        var subject = $"[Shakti] SAP Authorization Request #{request.RequestID} - Final Approval Complete";
        var hodComments = request.Timeline.FirstOrDefault(t => t.ApproverRole == ApproverRoles.HOD)?.Comments;
        var body = BuildEmailHtml(
            "SAP Authorization Request Approved",
            "The following SAP authorization request has completed Power User and HOD approval and is ready for execution.",
            request,
            hodComments);

        var cc = new List<string>();
        if (!string.IsNullOrWhiteSpace(request.EmployeeEmail))
        {
            cc.Add(request.EmployeeEmail);
        }
        cc.AddRange(_settings.FinalApprovalCc.Where(x => !string.IsNullOrWhiteSpace(x)));

        return SendAsync(_settings.FinalApprovalRecipient, cc, subject, body, cancellationToken);
    }

    private string BuildEmailHtml(
        string heading,
        string intro,
        RequestDetailsViewModel request,
        string? comments)
    {
        static string E(string? value) => WebUtility.HtmlEncode(value ?? string.Empty);

        var sb = new StringBuilder();
        sb.AppendLine("<div style='font-family:Segoe UI,Arial,sans-serif;color:#172b4d;max-width:640px;margin:0 auto;border:1px solid #d5e0ed;border-radius:8px;overflow:hidden;'>");
        sb.AppendLine("<div style='background:#00458c;color:#ffffff;padding:16px 24px;'>");
        sb.AppendLine($"<h2 style='margin:0;font-size:18px;'>{E(heading)}</h2>");
        sb.AppendLine("<div style='font-size:12px;opacity:0.9;margin-top:4px;'>Shakti – SAP Authorization Request System | L&amp;T Energy – CarbonLite Solutions</div>");
        sb.AppendLine("</div>");
        sb.AppendLine("<div style='padding:20px 24px;background:#ffffff;'>");
        sb.AppendLine($"<p style='margin-top:0;'>{E(intro)}</p>");
        sb.AppendLine("<table style='width:100%;border-collapse:collapse;font-size:13px;'>");
        AppendRow(sb, "Request ID", $"#{request.RequestID}");
        AppendRow(sb, "Employee", $"{request.EmployeeName} (PS No: {request.EmployeePsNo})");
        AppendRow(sb, "Request Type", request.RequestTypeName);
        AppendRow(sb, "Company / Unit", $"{request.CompanyName} / {request.UnitName}");
        AppendRow(sb, "SAP Module", request.ModuleName);
        AppendRow(sb, "Process", request.ProcessName);
        AppendRow(sb, "Current Status", RequestStatuses.GetDisplayLabel(request.RequestStatus));
        if (!string.IsNullOrWhiteSpace(comments))
        {
            AppendRow(sb, "Comments", comments);
        }
        sb.AppendLine("</table>");

        if (!string.IsNullOrWhiteSpace(_settings.PortalBaseUrl))
        {
            var baseUrl = _settings.PortalBaseUrl.TrimEnd('/');
            var link = $"{baseUrl}/SAPAuthorization/Details/{request.RequestID}";
            sb.AppendLine($"<p style='margin:20px 0 4px;'><a href='{E(link)}' style='display:inline-block;background:#00458c;color:#ffffff;text-decoration:none;padding:10px 18px;border-radius:6px;font-weight:600;'>View Request Details</a></p>");
        }

        sb.AppendLine("<p style='margin-top:20px;font-size:11px;color:#52647c;'>Note: For security reasons, supporting attachments are not emailed. Please view them securely inside the Shakti portal.</p>");
        sb.AppendLine("</div></div>");
        return sb.ToString();
    }

    private static void AppendRow(StringBuilder sb, string label, string value)
    {
        sb.AppendLine("<tr>");
        sb.AppendLine($"<td style='padding:8px 10px;border-bottom:1px solid #e9eef5;color:#52647c;font-weight:600;width:36%;'>{WebUtility.HtmlEncode(label)}</td>");
        sb.AppendLine($"<td style='padding:8px 10px;border-bottom:1px solid #e9eef5;color:#172b4d;'>{WebUtility.HtmlEncode(value)}</td>");
        sb.AppendLine("</tr>");
    }
}
