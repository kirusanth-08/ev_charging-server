// Services/EmailService.cs
// Service for sending various emails (welcome, password reset, deactivation, invitations)
// Uses SMTP settings from configuration
// HTML email templates with inline CSS for better compatibility
// Error handling to log email sending failures
// Invitation emails for Station Operators with registration links and expiry info

using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Configuration;

namespace EVCharging.Services
{
    public class EmailService
    {
        private readonly IConfiguration _configuration;
        private readonly string _smtpHost;
        private readonly int _smtpPort;
        private readonly string _smtpUsername;
        private readonly string _smtpPassword;
        private readonly string _fromEmail;
        private readonly string _fromName;

        public EmailService(IConfiguration configuration)
        {
            _configuration = configuration;
            _smtpHost = _configuration["EmailSettings:SmtpHost"] ?? "smtp.gmail.com";
            _smtpPort = int.Parse(_configuration["EmailSettings:SmtpPort"] ?? "587");
            _smtpUsername = _configuration["EmailSettings:SmtpUsername"] ?? "";
            _smtpPassword = _configuration["EmailSettings:SmtpPassword"] ?? "";
            _fromEmail = _configuration["EmailSettings:FromEmail"] ?? "";
            _fromName = _configuration["EmailSettings:FromName"] ?? "EV Charging System";
        }

        /// <summary>
        /// Send welcome email with credentials to new EV Owner
        /// </summary>
        public async Task SendWelcomeEmailAsync(string toEmail, string fullName, string nic, string password)
        {
            var subject = "Welcome to EV Charging System - Your Account Details";

            var body = $@"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
        .header {{ background: linear-gradient(135deg, #10b981 0%, #059669 100%); color: white; padding: 30px; text-align: center; border-radius: 10px 10px 0 0; }}
        .content {{ background: #f9fafb; padding: 30px; border-radius: 0 0 10px 10px; }}
        .credentials {{ background: white; padding: 20px; border-left: 4px solid #10b981; margin: 20px 0; border-radius: 5px; }}
        .credential-row {{ margin: 10px 0; }}
        .label {{ font-weight: bold; color: #059669; }}
        .value {{ font-family: 'Courier New', monospace; background: #f3f4f6; padding: 5px 10px; border-radius: 3px; display: inline-block; }}
        .warning {{ background: #fef3c7; border-left: 4px solid #f59e0b; padding: 15px; margin: 20px 0; border-radius: 5px; }}
        .footer {{ text-align: center; margin-top: 30px; color: #6b7280; font-size: 12px; }}
        .button {{ display: inline-block; background: #10b981; color: white; padding: 12px 30px; text-decoration: none; border-radius: 5px; margin: 20px 0; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>🔌 Welcome to EV Charging System</h1>
        </div>
        <div class='content'>
            <p>Dear <strong>{fullName}</strong>,</p>
            
            <p>Welcome to our EV Charging System! Your account has been successfully created. Below are your login credentials:</p>
            
            <div class='credentials'>
                <div class='credential-row'>
                    <span class='label'>Username (NIC):</span><br/>
                    <span class='value'>{nic}</span>
                </div>
                <div class='credential-row'>
                    <span class='label'>Temporary Password:</span><br/>
                    <span class='value'>{password}</span>
                </div>
            </div>
            
            <div class='warning'>
                <strong>⚠️ Important Security Notice:</strong><br/>
                For your security, please change your password after your first login. Keep your credentials confidential and do not share them with anyone.
            </div>
            
            <p>You can now:</p>
            <ul>
                <li>✅ Find nearby charging stations</li>
                <li>✅ Book charging slots</li>
                <li>✅ Track your charging history</li>
                <li>✅ Manage your vehicle details</li>
            </ul>
            
            <center>
                <a href='#' class='button'>Login to Your Account</a>
            </center>
            
            <p>If you did not create this account or have any questions, please contact our support team immediately.</p>
            
            <p>Best regards,<br/>
            <strong>EV Charging System Team</strong></p>
        </div>
        <div class='footer'>
            <p>This is an automated message. Please do not reply to this email.</p>
            <p>&copy; 2025 EV Charging System. All rights reserved.</p>
        </div>
    </div>
</body>
</html>";

            await SendEmailAsync(toEmail, subject, body);
        }

        /// <summary>
        /// Send password reset email
        /// </summary>
        public async Task SendPasswordResetEmailAsync(string toEmail, string fullName, string resetToken)
        {
            var subject = "Password Reset Request - EV Charging System";
            var resetLink = $"{_configuration["AppSettings:FrontendUrl"]}/reset-password?token={resetToken}";

            var body = $@"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
        .header {{ background: #ef4444; color: white; padding: 30px; text-align: center; border-radius: 10px 10px 0 0; }}
        .content {{ background: #f9fafb; padding: 30px; border-radius: 0 0 10px 10px; }}
        .button {{ display: inline-block; background: #ef4444; color: white; padding: 12px 30px; text-decoration: none; border-radius: 5px; margin: 20px 0; }}
        .footer {{ text-align: center; margin-top: 30px; color: #6b7280; font-size: 12px; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>🔐 Password Reset Request</h1>
        </div>
        <div class='content'>
            <p>Dear <strong>{fullName}</strong>,</p>
            
            <p>We received a request to reset your password. Click the button below to create a new password:</p>
            
            <center>
                <a href='{resetLink}' class='button'>Reset Password</a>
            </center>
            
            <p>This link will expire in 1 hour for security reasons.</p>
            
            <p>If you didn't request a password reset, please ignore this email or contact support if you have concerns.</p>
            
            <p>Best regards,<br/>
            <strong>EV Charging System Team</strong></p>
        </div>
        <div class='footer'>
            <p>&copy; 2025 EV Charging System. All rights reserved.</p>
        </div>
    </div>
</body>
</html>";

            await SendEmailAsync(toEmail, subject, body);
        }

        /// <summary>
        /// Send account deactivation notification
        /// </summary>
        public async Task SendDeactivationEmailAsync(string toEmail, string fullName)
        {
            var subject = "Account Deactivated - EV Charging System";

            var body = $@"
<!DOCTYPE html>
<html>
<body style='font-family: Arial, sans-serif; line-height: 1.6; color: #333;'>
    <div style='max-width: 600px; margin: 0 auto; padding: 20px;'>
        <h2>Account Deactivation Notice</h2>
        <p>Dear <strong>{fullName}</strong>,</p>
        <p>Your EV Charging System account has been deactivated as per your request.</p>
        <p>If you wish to reactivate your account, please contact our backoffice support team.</p>
        <p>Thank you for using our service.</p>
        <p>Best regards,<br/>EV Charging System Team</p>
    </div>
</body>
</html>";

            await SendEmailAsync(toEmail, subject, body);
        }

        /// <summary>
        /// Core email sending method
        /// </summary>
        private async Task SendEmailAsync(string toEmail, string subject, string body)
        {
            try
            {
                using var message = new MailMessage();
                message.From = new MailAddress(_fromEmail, _fromName);
                message.To.Add(new MailAddress(toEmail));
                message.Subject = subject;
                message.Body = body;
                message.IsBodyHtml = true;

                using var smtpClient = new SmtpClient(_smtpHost, _smtpPort);
                smtpClient.Credentials = new NetworkCredential(_smtpUsername, _smtpPassword);
                smtpClient.EnableSsl = true;

                await smtpClient.SendMailAsync(message);
            }
            catch (Exception ex)
            {
                // Log the error but don't throw - registration should succeed even if email fails
                Console.WriteLine($"Failed to send email to {toEmail}: {ex.Message}");
                throw new InvalidOperationException($"Email delivery failed: {ex.Message}");
            }
        }

        /// <summary>
        /// Send invitation email to Station Operator
        /// </summary>
        /// <param name="recipientEmail">Recipient email address</param>
        /// <param name="registrationLink">Registration link with token</param>
        /// <param name="expiryDate">Token expiry date</param>
        /// <returns>Send success</returns>
        public async Task SendInvitationEmailAsync(
            string recipientEmail,
            string registrationLink,
            DateTime expiryDate)
        {
            var subject = "Invitation to Join EV Charging System as Station Operator";
            var body = GenerateInvitationEmailBody(registrationLink, expiryDate);

            await SendEmailAsync(recipientEmail, subject, body);
        }

        /// <summary>
        /// Generate HTML email body for Station Operator invitation
        /// </summary>
        private string GenerateInvitationEmailBody(string registrationLink, DateTime expiryDate)
        {
            return $@"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {{
            font-family: Arial, sans-serif;
            line-height: 1.6;
            color: #333;
            max-width: 600px;
            margin: 0 auto;
            padding: 20px;
        }}
        .header {{
            background-color: #4CAF50;
            color: white;
            padding: 20px;
            text-align: center;
            border-radius: 5px 5px 0 0;
        }}
        .content {{
            background-color: #f9f9f9;
            padding: 30px;
            border: 1px solid #ddd;
            border-top: none;
        }}
        .button {{
            display: inline-block;
            padding: 12px 30px;
            background-color: #4CAF50;
            color: white;
            text-decoration: none;
            border-radius: 5px;
            margin: 20px 0;
        }}
        .footer {{
            text-align: center;
            padding: 20px;
            font-size: 12px;
            color: #666;
        }}
        .expiry-info {{
            background-color: #fff3cd;
            border: 1px solid #ffc107;
            padding: 10px;
            border-radius: 5px;
            margin: 15px 0;
        }}
        .info-box {{
            background-color: #e3f2fd;
            border-left: 4px solid #2196F3;
            padding: 15px;
            margin: 15px 0;
        }}
    </style>
</head>
<body>
    <div class='header'>
        <h1>🚗⚡ Welcome to EV Charging Platform</h1>
    </div>
    
    <div class='content'>
        <h2>You're Invited to Join as a Station Operator!</h2>
        
        <p>Hello,</p>
        
        <p>We're excited to invite you to join our EV Charging Platform as a <strong>Station Operator</strong>. You'll be able to manage charging stations, track bookings, and monitor your operations.</p>
        
        <div class='info-box'>
            <h3>📋 What You Need to Do:</h3>
            <ol>
                <li>Click the registration button below</li>
                <li>Create your Operator ID (unique identifier)</li>
                <li>Enter your full name</li>
                <li>Provide your phone number</li>
                <li>Set up a secure password</li>
            </ol>
        </div>
        
        <div style='text-align: center;'>
            <a href='{registrationLink}' class='button'>Complete Registration</a>
        </div>
        
        <div class='expiry-info'>
            <strong>⏰ Important:</strong> This invitation link will expire on <strong>{expiryDate:MMMM dd, yyyy 'at' HH:mm} UTC</strong>. 
            Please complete your registration before this date.
        </div>
        
        <div class='info-box'>
            <h3>🔒 Security Note:</h3>
            <p>This is a secure, one-time registration link. If you didn't expect this invitation or believe it was sent in error, please ignore this email or contact our support team.</p>
        </div>
        
        <p>If the button doesn't work, copy and paste this link into your browser:</p>
        <p style='word-break: break-all; color: #2196F3;'>{registrationLink}</p>
        
        <p>We're looking forward to having you on board!</p>
        
        <p>Best regards,<br>
        <strong>EV Charging Platform Team</strong></p>
    </div>
    
    <div class='footer'>
        <p>© 2025 EV Charging Platform. All rights reserved.</p>
        <p>This is an automated email. Please do not reply to this message.</p>
    </div>
</body>
</html>";
        }
    }
}