public static class ValidationMessageMapper
{
    public static string ToUserMessage(ValidationReport report)
    {
        if (report == null || report.IsValid)
            return string.Empty;

        for (int i = 0; i < report.Errors.Count; i++)
        {
            RecipeError error = report.Errors[i];
            switch (error.Code)
            {
                case RecipeErrorCode.NoIngredients: return "Добавьте хотя бы один ингредиент.";
                case RecipeErrorCode.TooManyIngredients: return "Слишком много ингредиентов в рецепте.";
                case RecipeErrorCode.DuplicateIngredient: return "Этот ингредиент уже добавлен.";
                case RecipeErrorCode.DropsOutOfRange: return "Количество капель вне допустимого диапазона.";
                case RecipeErrorCode.DropBudgetNotSpent: return "Нужно использовать весь бюджет капель.";
                case RecipeErrorCode.DropBudgetExceeded: return "Превышен бюджет капель.";
            }
        }

        return "Рецепт не прошёл проверку.";
    }
}
