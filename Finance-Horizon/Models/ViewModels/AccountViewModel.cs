using FH.Data.Enums;
using FH.Data.Models;
using JC.Core.Extensions;

namespace Finance_Horizon.Models.ViewModels;

public class AccountViewModel
{
    public string Id { get; }
    public string Name { get; }
    public string? Description { get; }
    public AccountType AccountType { get; }
    public string AccountTypeDisplay => AccountType.ToDisplayName();

    /// <summary>
    /// Whether the account has been closed.
    /// </summary>
    /// <remarks>
    /// Closing keeps everything already recorded against the account, so a closed one goes on appearing
    /// wherever history is shown and wherever an earlier month is being filled in. It has to say so every
    /// time, or a name in a list gives no clue that the account is no longer running.
    /// </remarks>
    public bool IsClosed { get; }

    public DateTime? ClosedDate { get; }
    public string? ClosedDateDisplay => ClosedDate?.ToLocalTime().ToString("d");

    public AccountViewModel(FinanceAccount account)
    {
        Id = account.Id;
        Name = account.Name;
        Description = account.Description;
        AccountType = account.AccountType;
        IsClosed = account.IsDeleted;
        ClosedDate = account.DeletedUtc;
    }
}
