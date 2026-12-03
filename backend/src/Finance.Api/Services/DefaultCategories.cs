using Finance.Api.Entities;

namespace Finance.Api.Services;

/// <summary>Categories every new user starts with.</summary>
public static class DefaultCategories
{
    private static readonly (string Name, CategoryType Type, string Icon, string Color)[] Items =
    [
        ("Продукти", CategoryType.Expense, "🛒", "#16A34A"),
        ("Кафе та ресторани", CategoryType.Expense, "🍽️", "#F59E0B"),
        ("Транспорт", CategoryType.Expense, "🚌", "#2563EB"),
        ("Житло", CategoryType.Expense, "🏠", "#7C3AED"),
        ("Комунальні послуги", CategoryType.Expense, "💡", "#0891B2"),
        ("Зв'язок та інтернет", CategoryType.Expense, "📱", "#0EA5E9"),
        ("Здоров'я", CategoryType.Expense, "💊", "#DC2626"),
        ("Розваги", CategoryType.Expense, "🎬", "#DB2777"),
        ("Одяг", CategoryType.Expense, "👕", "#9333EA"),
        ("Підписки", CategoryType.Expense, "🔁", "#4F46E5"),
        ("Інші витрати", CategoryType.Expense, "📦", "#64748B"),
        ("Зарплата", CategoryType.Income, "💼", "#16A34A"),
        ("Фриланс", CategoryType.Income, "💻", "#0891B2"),
        ("Подарунки", CategoryType.Income, "🎁", "#DB2777"),
        ("Відсотки", CategoryType.Income, "📈", "#F59E0B"),
        ("Інші доходи", CategoryType.Income, "💰", "#64748B"),
    ];

    public static IEnumerable<Category> For(Guid userId) => Items.Select(i => new Category
    {
        Id = Guid.CreateVersion7(),
        UserId = userId,
        Name = i.Name,
        Type = i.Type,
        Icon = i.Icon,
        Color = i.Color,
    });
}
