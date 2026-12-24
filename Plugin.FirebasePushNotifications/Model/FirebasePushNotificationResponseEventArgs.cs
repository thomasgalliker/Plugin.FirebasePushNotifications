using Plugin.FirebasePushNotifications.Extensions;

namespace Plugin.FirebasePushNotifications
{
    public class FirebasePushNotificationResponseEventArgs : FirebasePushNotificationDataEventArgs
    {
        public FirebasePushNotificationResponseEventArgs(IDictionary<string, object> data, NotificationCategoryType type)
            : base(data)
        {
            this.Type = type;
        }

        public NotificationCategoryType Type { get; }

        public override string ToString()
        {
            return $"Type={this.Type}, Data=[{this.Data.ToDebugString()}]";
        }
    }
}
