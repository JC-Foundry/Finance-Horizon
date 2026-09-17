using Finance_Horizon.Models;
using Finance_Horizon.Pages.Shared;
using Finance_Horizon.Services;
using JC.FileStorage.Models;
using Microsoft.AspNetCore.Authorization;

namespace Finance_Horizon.Pages;

/// <summary>The privacy policy, readable by anyone, signed in or not.</summary>
[AllowAnonymous]
public class PrivacyModel : PolicyPageModel
{
    public PrivacyModel(PolicyDocumentService documents)
        : base(documents)
    {
    }

    protected override StaticFile Source => StaticFileDictionary.PrivacyPolicy;
}
