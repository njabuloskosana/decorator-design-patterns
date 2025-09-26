namespace SimpleNotifications;

// Basic notification model
public record Notification(string Message, string Recipient, string Type = "Info");

// ==============================================================================
// 1. COMMON INTERFACE - Everyone must implement this (🥪 "It's still a sandwich")
// ==============================================================================
public interface INotifier
{
    Task SendAsync(Notification notification);
}

// ==============================================================================
// 2. BASE IMPLEMENTATION - The core "bread" 🍞
// ==============================================================================
public class BasicNotifier : INotifier
{
    public async Task SendAsync(Notification notification)
    {
        Console.WriteLine($"📧 Basic notification sent to {notification.Recipient}: {notification.Message}");
        await Task.Delay(50); // Simulate work
    }
}

// ==============================================================================
// 3. DECORATOR BASE - The "wrapper" that holds another INotifier 📦
// ==============================================================================
public abstract class NotifierDecorator : INotifier
{
    protected readonly INotifier _notifier; // 🔑 KEY: This is what we're "decorating"

    protected NotifierDecorator(INotifier notifier)
    {
        _notifier = notifier;
    }

    public virtual async Task SendAsync(Notification notification)
    {
        await _notifier.SendAsync(notification); // 🔄 Delegate to the wrapped object
    }
}

// ==============================================================================
// 4. CONCRETE DECORATORS - Each adds ONE behavior (sandwich ingredients 🧀🥬🍅)
// ==============================================================================

// Email decorator - adds email sending
public class EmailDecorator : NotifierDecorator
{
    public EmailDecorator(INotifier notifier) : base(notifier) { }

    public override async Task SendAsync(Notification notification)
    {
        await base.SendAsync(notification); // 🥪 First, let wrapped object do its thing

        // Add email functionality
        Console.WriteLine($"📧 Email sent to {notification.Recipient}@company.com");
        await Task.Delay(100); // Simulate email sending
    }
}

// SMS decorator - adds SMS for urgent messages only
public class SmsDecorator : NotifierDecorator
{
    public SmsDecorator(INotifier notifier) : base(notifier) { }

    public override async Task SendAsync(Notification notification)
    {
        await base.SendAsync(notification); // 🥪 Delegate first

        // Only send SMS for urgent notifications (business logic!)
        if (IsUrgent(notification.Type))
        {
            var smsMessage = TruncateForSms(notification.Message);
            Console.WriteLine($"📱 SMS sent: {smsMessage}");
            await Task.Delay(150); // Simulate SMS sending
        }
    }

    private bool IsUrgent(string type) =>
        type.Equals("Error", StringComparison.OrdinalIgnoreCase) ||
        type.Equals("Critical", StringComparison.OrdinalIgnoreCase);

    private string TruncateForSms(string message) =>
        message.Length > 160 ? message[..157] + "..." : message;
}

// Push notification decorator
public class PushDecorator : NotifierDecorator
{
    public PushDecorator(INotifier notifier) : base(notifier) { }

    public override async Task SendAsync(Notification notification)
    {
        await base.SendAsync(notification); // 🥪 The pattern: delegate, then add behavior

        Console.WriteLine($"📲 Push notification sent to {notification.Recipient}'s device");
        await Task.Delay(80); // Simulate push notification
    }
}

// Priority decorator - modifies the message before delegating
public class PriorityDecorator : NotifierDecorator
{
    private readonly string _priority;

    public PriorityDecorator(INotifier notifier, string priority = "Normal") : base(notifier)
    {
        _priority = priority;
    }

    public override async Task SendAsync(Notification notification)
    {
        // 🎯 This decorator modifies BEFORE delegating (unlike others)
        var priorityMessage = _priority switch
        {
            "High" => $"⚡ HIGH PRIORITY: {notification.Message}",
            "Urgent" => $"🚨 URGENT: {notification.Message}",
            "Low" => $"💬 {notification.Message}",
            _ => notification.Message
        };

        var prioritizedNotification = notification with { Message = priorityMessage };

        if (_priority == "High" || _priority == "Urgent")
        {
            Console.WriteLine($"⚡ Processing {_priority} priority notification");
        }

        await base.SendAsync(prioritizedNotification);
    }
}

// Retry decorator - adds resilience
public class RetryDecorator : NotifierDecorator
{
    private readonly int _maxRetries;

    public RetryDecorator(INotifier notifier, int maxRetries = 3) : base(notifier)
    {
        _maxRetries = maxRetries;
    }

    public override async Task SendAsync(Notification notification)
    {
        // 🔄 Retry loop with exponential backoff
        for (int attempt = 1; attempt <= _maxRetries; attempt++)
        {
            try
            {
                await base.SendAsync(notification);

                if (attempt > 1)
                {
                    Console.WriteLine($"✅ Notification succeeded on attempt {attempt}");
                }
                return;
            }
            catch (Exception ex)
            {
                if (attempt == _maxRetries)
                {
                    Console.WriteLine($"❌ All {_maxRetries} attempts failed: {ex.Message}");
                    throw;
                }

                Console.WriteLine($"⚠️ Attempt {attempt} failed, retrying...");
                await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, attempt - 1))); // Exponential backoff
            }
        }
    }
}

// Rate limiting decorator - prevents spam
/*
 * Imagine a user accidentally triggers 20 notifications in 10 seconds, or a buggy system sends hundreds of emails. This decorator says: "Whoa there! Max 5 notifications per recipient per minute!"
 */
public class RateLimitDecorator : NotifierDecorator
{
    private readonly Dictionary<string, Queue<DateTime>> _requestHistory = new();
    private readonly int _maxPerMinute;

    public RateLimitDecorator(INotifier notifier, int maxPerMinute = 5) : base(notifier)
    {
        _maxPerMinute = maxPerMinute;
    }

    public override async Task SendAsync(Notification notification)
    {
        var now = DateTime.UtcNow;
        var key = notification.Recipient;

        if (!_requestHistory.TryGetValue(key, out var history))
        {
            history = new Queue<DateTime>();
            _requestHistory[key] = history;
        }

        // Remove old entries (older than 1 minute)
        while (history.Count > 0 && now - history.Peek() > TimeSpan.FromMinutes(1))
        {
            history.Dequeue();
        }

        // Check rate limit - if exceeded, DON'T delegate (drop the notification)
        if (history.Count >= _maxPerMinute)
        {
            Console.WriteLine($"🚦 Rate limit exceeded for {notification.Recipient}. Skipping notification.");
            return;
        }

        history.Enqueue(now);
        await base.SendAsync(notification);
    }
}

// Timestamp decorator
public class TimestampDecorator : NotifierDecorator
{
    public TimestampDecorator(INotifier notifier) : base(notifier) { }

    public override async Task SendAsync(Notification notification)
    {
        var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        var timestampedNotification = notification with
        {
            Message = $"[{timestamp}] {notification.Message}"
        };

        await base.SendAsync(timestampedNotification);
    }
}

// ==============================================================================
// 5. FLUENT API - Makes building decorator chains easy 🥪👨‍🍳
// ==============================================================================
public static class NotifierExtensions
{
    // Each method wraps the current notifier in a new decorator
    public static INotifier WithEmail(this INotifier notifier) =>
        new EmailDecorator(notifier);

    public static INotifier WithSms(this INotifier notifier) =>
        new SmsDecorator(notifier);

    public static INotifier WithPush(this INotifier notifier) =>
        new PushDecorator(notifier);

    public static INotifier WithPriority(this INotifier notifier, string priority) =>
        new PriorityDecorator(notifier, priority);

    public static INotifier WithRetry(this INotifier notifier, int maxRetries = 3) =>
        new RetryDecorator(notifier, maxRetries);

    public static INotifier WithRateLimit(this INotifier notifier, int maxPerMinute = 5) =>
        new RateLimitDecorator(notifier, maxPerMinute);

    public static INotifier WithTimestamp(this INotifier notifier) =>
        new TimestampDecorator(notifier);
}

// Business service using notifications
public class UserService
{
    private readonly INotifier _notifier;

    // 🎯 KEY POINT: UserService doesn't care what type of INotifier it gets!
    // Could be BasicNotifier or a complex chain of decorators - same interface
    public UserService(INotifier notifier)
    {
        _notifier = notifier;
    }

    public async Task RegisterUser(string username)
    {
        // User registration logic...
        Console.WriteLine($"User {username} registered successfully");

        // Send welcome notification
        await _notifier.SendAsync(new Notification(
            $"Welcome {username}! Your account has been created.",
            username,
            "Info"
        ));
    }

    public async Task ResetPassword(string username)
    {
        // Password reset logic...
        Console.WriteLine($"Password reset for {username}");

        // Send security alert (will trigger SMS due to "Critical" type)
        await _notifier.SendAsync(new Notification(
            "Security Alert: Password reset requested. Contact support if this wasn't you.",
            username,
            "Critical" // 🔥 This will trigger SMS if SmsDecorator is in the chain!
        ));
    }

    public async Task SendPromotion(string username)
    {
        // Send promotional notification
        await _notifier.SendAsync(new Notification(
            "Special offer: 50% off premium features this week only!",
            username,
            "Marketing"
        ));
    }
}

// Main program demonstrating usage
public class Program
{
    public static async Task Main(string[] args)
    {
        Console.WriteLine("=== 🥪 Notification Decorator Pattern Demo 🥪 ===\n");

        // Example 1: Basic notification (just the bread 🍞)
        Console.WriteLine("--- Basic Notification ---");
        var basicNotifier = new BasicNotifier();
        await basicNotifier.SendAsync(new Notification("Hello World!", "user1"));

        Console.WriteLine("\n--- Multi-Channel Sandwich 🥪 ---");

        // Example 2: Building a "notification sandwich" with multiple layers
        var multiChannelNotifier = new BasicNotifier()  // 🍞 Start with bread
            .WithTimestamp()    // 🧈 Add timestamp spread
            .WithEmail()        // 🧀 Add email cheese
            .WithSms()          // 🥬 Add SMS lettuce
            .WithPush();        // 🍅 Add push tomato

        await multiChannelNotifier.SendAsync(new Notification(
            "Your order has been shipped!",
            "customer123",
            "Info"
        ));

        Console.WriteLine("\n--- High Priority with Retry ---");

        // Example 3: High priority with retry (order matters!)
        var priorityNotifier = new BasicNotifier()
            .WithRetry(maxRetries: 2)
            .WithPriority("High")   // This will modify the message
            .WithEmail()
            .WithSms();

        await priorityNotifier.SendAsync(new Notification(
            "Payment failed for your subscription",
            "customer456",
            "Error"
        ));

        Console.WriteLine("\n--- Rate Limited Notifications ---");

        // Example 4: Rate limiting demo - watch some get dropped!
        var rateLimitedNotifier = new BasicNotifier()
            .WithRateLimit(maxPerMinute: 2)
            .WithEmail();

        // Try to send 4 notifications quickly (only 2 should go through)
        for (int i = 1; i <= 4; i++)
        {
            await rateLimitedNotifier.SendAsync(new Notification(
                $"Bulk notification #{i}",
                "bulk_user",
                "Info"
            ));
        }

        Console.WriteLine("\n--- Business Service Example ---");

        // Example 5: Enterprise-level "sandwich" 🥪
        var comprehensiveNotifier = new BasicNotifier()
            .WithTimestamp()
            .WithEmail()
            .WithSms()
            .WithPush()
            .WithRetry()
            .WithRateLimit();

        var userService = new UserService(comprehensiveNotifier);

        await userService.RegisterUser("john_doe");
        await Task.Delay(1000);

        await userService.ResetPassword("jane_smith");
        await Task.Delay(1000);

        await userService.SendPromotion("bob_johnson");

        Console.WriteLine("\nPress any key to exit...");

        if (Console.IsInputRedirected == false && Environment.UserInteractive)
        {
            Console.ReadKey();
        }
    }
}


// Bonus:
// Factory class for common notification setups 
public static class NotifierFactory
{
    public static INotifier CreateBasic() =>
        new BasicNotifier();

    public static INotifier CreateStandard() =>
        new BasicNotifier()
            .WithEmail()
            .WithTimestamp();

    public static INotifier CreateEnterprise() =>
        new BasicNotifier()
            .WithTimestamp()
            .WithEmail()
            .WithSms()
            .WithPush()
            .WithRetry(maxRetries: 3)
            .WithRateLimit(maxPerMinute: 10);

    public static INotifier CreateUrgent() =>
        new BasicNotifier()
            .WithPriority("Urgent")
            .WithEmail()
            .WithSms()
            .WithPush()
            .WithRetry(maxRetries: 5);

    public static INotifier CreateBulk() =>
        new BasicNotifier()
            .WithEmail()
            .WithRateLimit(maxPerMinute: 100);
}


/*
   // Instead of this:
    var comprehensiveNotifier = new BasicNotifier()
        .WithTimestamp()
        .WithEmail()
        .WithSms()
        .WithPush()
        .WithRetry()
        .WithRateLimit();

    // Could use this:
    var comprehensiveNotifier = NotifierFactory.CreateEnterprise();

    // Or for the user service:
    var userService = new UserService(NotifierFactory.CreateUrgent());

 */