// The three orders. None means "not set": on a DeliveryObject it is worked out from the
// object's name; on a TableSnapPoint it means "accepts anything" unless the name says otherwise.
public enum FoodType
{
    None,
    Burger,
    Donut,
    Milk
}

public static class FoodTypeInfo
{
    // Looks for burger / donut / milk in a GameObject name, so naming is enough to set it up
    public static FoodType FromName(string objectName)
    {
        if (string.IsNullOrEmpty(objectName)) return FoodType.None;

        string n = objectName.ToLowerInvariant();

        if (n.Contains("burger")) return FoodType.Burger;
        if (n.Contains("donut") || n.Contains("doughnut")) return FoodType.Donut;
        if (n.Contains("milk")) return FoodType.Milk;

        return FoodType.None;
    }

    public static string Destination(FoodType type)
    {
        switch (type)
        {
            case FoodType.Burger: return "the table with one person";
            case FoodType.Donut: return "the table with two people";
            case FoodType.Milk: return "the table with three people";
            default: return "";
        }
    }
}