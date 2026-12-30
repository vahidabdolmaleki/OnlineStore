namespace Shop.Admin.Pages.Articles;

internal static class ArticleSlug
{
    public static string FromInput(string value) => System.Text.RegularExpressions.Regex.Replace(value.Trim(), @"[\s\u200C]+", "-");
}
