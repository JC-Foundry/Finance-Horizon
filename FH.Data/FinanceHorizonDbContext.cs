using JC.Communication.Logging.Data;
using JC.Communication.Logging.Models.Email;
using JC.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace FH.Data;

public class FinanceHorizonDbContext : DataDbContext, IEmailDbContext
{
    public FinanceHorizonDbContext(DbContextOptions options) : base(options)
    {
    }

    public DbSet<EmailLog> EmailLogs { get; set; }
    public DbSet<EmailRecipientLog> EmailRecipientLogs { get; set; }
    public DbSet<EmailContentLog> EmailContentLogs { get; set; }
    public DbSet<EmailAttachmentLog> EmailAttachmentLogs { get; set; }
    public DbSet<EmailSentLog> EmailSentLogs { get; set; }
}