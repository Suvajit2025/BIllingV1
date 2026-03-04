using Newtonsoft.Json;

public class SubscriptionService
{
    public class SubInfo
    {
        public int DaysLeft { get; set; }
        public bool IsExpired { get; set; }
        public bool ShouldWarn { get; set; }
        public string Contact { get; set; }
    }

    public static async Task<SubInfo> GetStatus()
    {
        var path = Path.Combine(Directory.GetCurrentDirectory(), "subscription.json");

        var info = new SubInfo
        {
            DaysLeft = 999,
            IsExpired = false,
            ShouldWarn = false,
            Contact = "Contact Support"
        };

        if (!File.Exists(path))
            return info;

        var json = await File.ReadAllTextAsync(path);
        dynamic data = JsonConvert.DeserializeObject(json);

        // 🔒 Explicit casting (VERY IMPORTANT)
        DateTime expiry = DateTime.Parse((string)data.Subscription.ExpiryDate);
        bool isActive = (bool)data.Subscription.IsActive;

        int warningDays = 7; // default
        if (data.Subscription.WarningDays != null)
            warningDays = Convert.ToInt32(data.Subscription.WarningDays);

        info.DaysLeft = (expiry.Date - DateTime.Today).Days;

        info.IsExpired = !isActive || info.DaysLeft < 0;

        info.ShouldWarn =
            isActive &&
            info.DaysLeft >= 0 &&
            info.DaysLeft <= warningDays;

        info.Contact = data.Subscription.SupportContact?.ToString() ?? "Contact Support";

        return info;
    }
}
