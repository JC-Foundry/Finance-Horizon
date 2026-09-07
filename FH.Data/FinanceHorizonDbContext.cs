using JC.Communication.Extensions;
using JC.Communication.Logging.Data;
using JC.Communication.Logging.Models.Email;
using JC.Communication.Logging.Models.Notifications;
using JC.Communication.Notifications.Data;
using JC.Communication.Notifications.Models;
using JC.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace FH.Data;

public class FinanceHorizonDbContext : DataDbContext, IEmailDbContext, INotificationDbContext
{
    public FinanceHorizonDbContext(DbContextOptions options) : base(options)
    {
    }

    //JC.Communication Email DB Tables
    public DbSet<EmailLog> EmailLogs { get; set; }
    public DbSet<EmailRecipientLog> EmailRecipientLogs { get; set; }
    public DbSet<EmailContentLog> EmailContentLogs { get; set; }
    public DbSet<EmailAttachmentLog> EmailAttachmentLogs { get; set; }
    public DbSet<EmailSentLog> EmailSentLogs { get; set; }
    
    //JC.Communication Notifications DB Tables
    public DbSet<Notification> Notifications { get; set; }
    public DbSet<NotificationStyle> NotificationStyles { get; set; }
    public DbSet<NotificationLog> NotificationLogs { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyEmailMappings();
        modelBuilder.ApplyNotificationMappings();
    }

    
}