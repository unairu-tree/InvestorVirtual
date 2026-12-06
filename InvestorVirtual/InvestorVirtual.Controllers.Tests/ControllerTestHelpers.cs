namespace InvestorVirtual.Controllers.Tests;

using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using MockQueryable.Moq;
using Moq;

internal static class ControllerTestHelpers
{
    public static void SetUser(Controller controller, string? userId)
    {
        DefaultHttpContext context = new();
        context.TraceIdentifier = "trace-test";
        context.User = CreatePrincipal(userId);
        controller.ControllerContext = new ControllerContext { HttpContext = context };
        controller.TempData = new TempDataDictionary(context, Mock.Of<ITempDataProvider>());
    }

    public static void SetUser(ControllerBase controller, string? userId)
    {
        DefaultHttpContext context = new();
        context.TraceIdentifier = "trace-test";
        context.User = CreatePrincipal(userId);
        controller.ControllerContext = new ControllerContext { HttpContext = context };
    }

    public static ClaimsPrincipal CreatePrincipal(string? userId) => new(
        new ClaimsIdentity(userId is null ? [] : [new Claim(ClaimTypes.NameIdentifier, userId)], "UnitTest"));

    public static T GetProperty<T>(object value, string name) =>
        (T)value.GetType().GetProperty(name)!.GetValue(value)!;

    public static IQueryable<TEntity> BuildMockQuery<TEntity>(this IEnumerable<TEntity> items)
        where TEntity : class => items.ToList().BuildMockDbSet().Object;
}
