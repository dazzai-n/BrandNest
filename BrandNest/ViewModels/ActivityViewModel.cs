using System;

namespace BrandNest.ViewModels;

/// <summary>An activity timeline entry.</summary>
public class ActivityViewModel
{
    public int Id { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}