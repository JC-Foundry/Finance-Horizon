using FH.Data.Extensions;
using FH.Data.Models;
using FH.Data.Models.Snapshots;
using JC.Communication.Extensions;
using JC.Communication.Logging.Data;
using JC.Communication.Logging.Models.Email;
using JC.Communication.Logging.Models.Notifications;
using JC.Communication.Notifications.Data;
using JC.Communication.Notifications.Models;
using JC.Core.Data;
using JC.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace FH.Data;

public class FinancialHorizonDbContext : DataDbContext, IEmailDbContext, INotificationDbContext
{
    private readonly IUserInfo _userInfo;

    /// <summary>The user every <see cref="Abstractions.IOwnership"/> query is scoped to.</summary>
    /// <remarks>
    /// Read live rather than captured in the constructor, because the context can be resolved before
    /// the identity middleware has projected the signed-in user onto <see cref="IUserInfo"/>.
    /// </remarks>
    public string CurrentUserId => _userInfo.UserId;

    public FinancialHorizonDbContext(DbContextOptions options, IUserInfo userInfo) : base(options)
    {
        _userInfo = userInfo;
    }

    //Financial Horizon DB Tables
    public DbSet<FinanceAccount> FinanceAccounts { get; set; }
    public DbSet<RecurringPayment> RecurringPayments { get; set; }
    public DbSet<RecurringPaymentRate> RecurringPaymentRates { get; set; }
    public DbSet<AccountSnapshot> AccountSnapshots { get; set; }
    public DbSet<CreditSnapshot> CreditSnapshots { get; set; }
    public DbSet<SnapshotNote> SnapshotNotes { get; set; }
    public DbSet<ApplicationSettings> ApplicationSettings { get; set; }
    public DbSet<DashboardPanel> DashboardPanels { get; set; }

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

        // SnapshotBase carries shared columns, not a table. Ignoring it keeps AccountSnapshot and
        // CreditSnapshot as two independent roots with their own tables, rather than leaving EF to
        // decide whether the pair is a TPH hierarchy — a choice convention would otherwise settle
        // silently and then bake into the first migration.
        modelBuilder.Ignore<SnapshotBase>();

        modelBuilder.Entity<FinanceAccount>(account =>
        {
            account.HasIndex(a => a.OwnerId);
        });

        modelBuilder.Entity<RecurringPayment>(payment =>
        {
            payment.HasIndex(p => p.OwnerId);

            // Optional: a payment need not belong to an account. Clearing the reference rather than
            // cascading keeps the payment and its rate history when an account is removed.
            payment.HasOne(p => p.Account)
                .WithMany()
                .HasForeignKey(p => p.AccountId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<RecurringPaymentRate>(rate =>
        {
            // A rate has no meaning apart from its payment, so it goes when the payment does.
            rate.HasOne(r => r.RecurringPayment)
                .WithMany()
                .HasForeignKey(r => r.RecurringPaymentId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        ConfigureSnapshot<AccountSnapshot>(modelBuilder);
        ConfigureSnapshot<CreditSnapshot>(modelBuilder);

        modelBuilder.Entity<SnapshotNote>(note =>
        {
            // The link to a snapshot cannot be a foreign key: the same three columns would have to
            // satisfy a constraint against both snapshot tables at once, so every note would need a
            // matching row in each. They are indexed instead and the association is resolved in
            // application code — which is also why the Notes navigation is ignored below.
            note.HasIndex(n => new { n.SnapshotYear, n.SnapshotMonth, n.AccountId });

            note.HasOne(n => n.Account)
                .WithMany()
                .HasForeignKey(n => n.AccountId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Last, so every entity above is in the model before it is enumerated.
        modelBuilder.ApplyOwnershipFilters(this);
    }

    private static void ConfigureSnapshot<TSnapshot>(ModelBuilder modelBuilder) where TSnapshot : SnapshotBase
        => modelBuilder.Entity<TSnapshot>(snapshot =>
        {
            snapshot.HasIndex(s => s.OwnerId);

            // Not expressible as a relationship — see the note on SnapshotNote above.
            snapshot.Ignore(s => s.Notes);

            // Financial history outlives the account it was recorded against, so removal is refused
            // while snapshots remain rather than taking them along.
            snapshot.HasOne(s => s.Account)
                .WithMany()
                .HasForeignKey(s => s.AccountId)
                .OnDelete(DeleteBehavior.Restrict);
        });
}
