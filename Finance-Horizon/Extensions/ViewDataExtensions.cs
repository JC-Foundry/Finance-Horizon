using Finance_Horizon.Enums;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace Finance_Horizon.Extensions;

/// <summary>
/// The page-declared conventions the layout reads: title, description and section.
/// </summary>
/// <remarks>
/// Typed accessors rather than raw indexing, so the keys live in one place and an enum read back from
/// the loosely-typed dictionary cannot throw on an unboxing cast. A page that declares no section is
/// treated as <see cref="ViewSection.Public"/>, which is the safe default: it renders the marketing
/// chrome rather than an app shell whose navigation the page never asked for.
/// </remarks>
public static class ViewDataExtensions
{
    public const string TitleKey = "Title";
    public const string DescriptionKey = "Description";
    public const string SectionKey = "Section";

    public static void SetTitle(this ViewDataDictionary viewData, string title)
        => viewData[TitleKey] = title;

    public static string? GetTitle(this ViewDataDictionary viewData)
        => viewData[TitleKey] as string;

    public static void SetDescription(this ViewDataDictionary viewData, string description)
        => viewData[DescriptionKey] = description;

    public static string? GetDescription(this ViewDataDictionary viewData)
        => viewData[DescriptionKey] as string;

    public static void SetSection(this ViewDataDictionary viewData, ViewSection section)
        => viewData[SectionKey] = section;

    public static ViewSection GetSection(this ViewDataDictionary viewData)
        => viewData[SectionKey] is ViewSection section ? section : ViewSection.Public;
}
