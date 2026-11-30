namespace MpftClinicSpace.Web.Services.Email;

public static class EmailServiceCollectionExtensions
{
    /// <summary>Registers the email sender chosen by the Email:Mode setting.</summary>
    public static IServiceCollection AddEmail(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(EmailOptions.SectionName);
        services.Configure<EmailOptions>(section);

        var mode = section.GetValue<EmailDeliveryMode>(nameof(EmailOptions.Mode));
        if (mode == EmailDeliveryMode.Smtp)
        {
            services.AddTransient<IEmailSender, SmtpEmailSender>();
        }
        else
        {
            services.AddTransient<IEmailSender, FileEmailSender>();
        }

        return services;
    }
}
