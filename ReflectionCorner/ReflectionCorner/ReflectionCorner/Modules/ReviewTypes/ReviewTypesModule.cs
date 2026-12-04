using ReflectionCorner.Modules.ReviewTypes.Services;

namespace ReflectionCorner.Modules.ReviewTypes;

public static class ReviewTypesModule
{
    public static IServiceCollection AddReviewTypesModule(this IServiceCollection services)
    {
        services.AddScoped<IReviewTypeService, ReviewTypeService>();
        return services;
    }
}
