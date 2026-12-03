namespace DistroFlow.Application.Common;

// Lets the Application layer react to a unique index without depending on EF Core or Npgsql.
public class UniqueConstraintViolationException(string constraintName, Exception innerException)
    : Exception($"Unique constraint '{constraintName}' was violated.", innerException)
{
    public string ConstraintName { get; } = constraintName;
}

public static class ConstraintNames
{
    public const string EmployeeCodePerTenant = "IX_Employees_TenantId_EmployeeCode";

    public const string ProductSkuPerTenant = "IX_Products_TenantId_Sku";

    public const string PriceListNamePerTenant = "IX_PriceLists_TenantId_Name";

    public const string PriceListItemPerProduct = "IX_PriceListItems_PriceListId_ProductId";

    public const string RetailerCodePerTenant = "IX_Retailers_TenantId_Code";
}
