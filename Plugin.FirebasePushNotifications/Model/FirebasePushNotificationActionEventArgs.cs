using Plugin.FirebasePushNotifications.Extensions;

namespace Plugin.FirebasePushNotifications
{
    public class FirebasePushNotificationActionEventArgs : FirebasePushNotificationDataEventArgs
    {
        public FirebasePushNotificationActionEventArgs(IDictionary<string, object> data, NotificationAction action, NotificationCategoryType type)
            : base(data)
        {
            this.Action = action;
            this.Type = type;
        }

        public NotificationAction Action { get; }

        public NotificationCategoryType Type { get; }

        public override string ToString()
        {
            return $"Action.Id={(this.Action is NotificationAction action ? $"\"{action.Id}\"" : "null")}, Type={this.Type}, Data=[{this.Data.ToDebugString()}]";
        }
    }
}