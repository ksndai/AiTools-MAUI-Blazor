namespace AiTools.Core.Share.Utilities;

public static class PropertyDisplayHelper
{
    /// <summary>
    /// 式木から [Display(Name)] を取得します。
    /// </summary>
    public static string GetDisplayName(LambdaExpression? expression)
    {
        if (expression?.Body is not MemberExpression memberExpr)
        {
            if (expression?.Body is UnaryExpression { Operand: MemberExpression innerMember })
            {
                memberExpr = innerMember;
            }
            else
            {
                return string.Empty;
            }
        }

        var prop = memberExpr.Member as PropertyInfo;
        var displayAttr = prop?.GetCustomAttribute<DisplayAttribute>();
        return displayAttr?.GetName() ?? prop?.Name ?? string.Empty;
    }

    public static string GetDisplayName<T>(Expression<Func<T>>? expression) =>
        GetDisplayName((LambdaExpression?)expression);

    public static string GetDisplayName<TModel, TProp>(Expression<Func<TModel, TProp>> expression) =>
        GetDisplayName((LambdaExpression)expression);
}
