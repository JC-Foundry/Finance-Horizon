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

    public AccountViewModel(FinanceAccount account)
    {
        Id = account.Id;
        Name = account.Name;
        Description = account.Description;
        AccountType = account.AccountType;
    }
}