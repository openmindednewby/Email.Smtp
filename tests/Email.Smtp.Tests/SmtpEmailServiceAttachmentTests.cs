using Email.Abstractions;
using Email.Abstractions.Abstractions;
using Email.Smtp.Configuration;
using Email.Smtp.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Email.Smtp.Tests;

public sealed class SmtpEmailServiceAttachmentTests
{
  private sealed class CapturingTransportEmailService(
    IOptions<SmtpOptions> options,
    IEmailTemplateRenderer templateRenderer,
    ILogger<SmtpEmailService> logger)
    : SmtpEmailService(options, templateRenderer, logger)
  {
    public MimeMessage? Captured { get; private set; }

    protected override Task SendViaSmtpAsync(MimeMessage message, CancellationToken cancellationToken)
    {
      Captured = message;
      return Task.CompletedTask;
    }
  }

  [Fact]
  public async Task SendAsync_WithPdfAttachment_AddsItAsMimePart()
  {
    var service = BuildService();
    var message = new EmailMessage
    {
      To = new EmailRecipient { Address = "buyer@example.com" },
      FromAddress = "billing@example.com",
      Subject = "Your invoice",
      HtmlBody = "<p>Invoice attached</p>",
      Attachments = [new EmailAttachment { FileName = "invoice-2026-12.pdf", ContentType = "application/pdf", Content = [0x25, 0x50, 0x44, 0x46] }],
    };

    await service.SendAsync(message);

    var part = service.Captured!.Attachments.OfType<MimePart>().Single();
    using var stream = new MemoryStream();
    await part.Content!.DecodeToAsync(stream);
    part.FileName.Should().Be("invoice-2026-12.pdf");
    part.ContentType.MimeType.Should().Be("application/pdf");
    stream.ToArray().Should().Equal(0x25, 0x50, 0x44, 0x46);
  }

  [Fact]
  public async Task SendAsync_WithoutAttachments_AddsNoMimePart()
  {
    var service = BuildService();
    var message = new EmailMessage
    {
      To = new EmailRecipient { Address = "buyer@example.com" },
      FromAddress = "billing@example.com",
      Subject = "Your invoice",
      HtmlBody = "<p>Invoice attached</p>",
    };

    await service.SendAsync(message);

    service.Captured!.Attachments.Should().BeEmpty();
  }

  private static CapturingTransportEmailService BuildService() => new(
    Options.Create(new SmtpOptions
    {
      Host = "127.0.0.1",
      Port = 9,
      UseSsl = false,
      FromAddress = "noreply@test.local",
      FromName = "Test Sender",
    }),
    new Mock<IEmailTemplateRenderer>().Object,
    new Mock<ILogger<SmtpEmailService>>().Object);
}
