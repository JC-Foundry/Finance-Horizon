using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using FH.Data.Enums;
using FH.Data.Models;

namespace Finance_Horizon.Models.InputModels;

public class AccountInputModel
{
    [Required]
    [MaxLength(100)]
    [DisplayName("Name")]
    public string Name { get; set; } = string.Empty;

    [MaxLength(10240)]
    [DisplayName("Description (optional)")]
    public string? Description { get; set; }

    // Nullable so the placeholder can post nothing, rather than binding to a real type the user never picked.
    [DisplayName("Account type")]
    public AccountType? AccountType { get; set; }

    public AccountInputModel()
    {
    }

    public AccountInputModel(FinanceAccount account)
    {
        Name = account.Name;
        Description = account.Description;
        AccountType = account.AccountType;
    }

    /// <summary>
    /// Applies the details that can change over an account's life.
    /// </summary>
    /// <remarks>
    /// The type is deliberately left out. Snapshots are stored by type, so it is fixed once the account
    /// exists and is only ever set through <see cref="FillForNew"/>.
    /// </remarks>
    public void Fill(FinanceAccount account)
    {
        account.Name = Name;
        account.Description = Description;
    }

    public void FillForNew(FinanceAccount account)
    {
        // Left unchosen this is zero, which is no type at all, so the service's own check refuses it.
        account.AccountType = AccountType.GetValueOrDefault();
        Fill(account);
    }
}
