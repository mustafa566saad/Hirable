namespace Hirable.Core.Entities.System;

/// <summary>
/// Catalog of purchasable credit bundles displayed to HR users.
/// </summary>
public class CreditPackage
{
    public int Id { get; set; }

    /// <summary>e.g. "Starter 10", "Pro 50", "Enterprise 200"</summary>
    public string Name { get; set; } = string.Empty;

    public int Credits { get; set; }
    public decimal PriceUsd { get; set; }
    public bool IsActive { get; set; } = true;
}
