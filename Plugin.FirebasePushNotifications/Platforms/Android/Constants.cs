namespace Plugin.FirebasePushNotifications
{
    internal static partial class Constants
    {
        public static string DefaultNotificationChannelId = "default_channel_id";
        public static string DefaultNotificationChannelName = "Default";

        internal const string ExtraFirebaseProcessIntentHandled = "EXTRA_FIREBASE_PROCESS_INTENT_HANDLED";

        public const string MetadataIconKey = "com.google.firebase.messaging.default_notification_icon";
        public const string MetadataColorKey = "com.google.firebase.messaging.default_notification_color";
        public const string MetadataDefaultNotificationChannelId = "com.google.firebase.messaging.default_notification_channel_id";

        public const string GcmNotificationTitleKey = "gcm.notification.title";
        public const string GcmNotificationBodyKey = "gcm.notification.body";
        public const string GcmNotificationClickActionKey = "gcm.notification.click_action";
        public const string GcmNotificationCountKey = "gcm.notification.notification_count";
        public const string GcmNotificationAndroidChannelIdKey = "gcm.notification.android_channel_id";
        public const string GcmNotificationTagKey = "gcm.notification.tag";
        public const string TextKey = "text";
        public const string SubtitleKey = "subtitle";
        public const string MessageKey = "message";
        public const string AlertKey = "alert";
        public const string IdKey = "id";
        public const string CategoryKey = "category";
        public const string ClickActionKey = "click_action";
        public const string NotificationCategoryKey = "notification_category";
        public const string UseFullIntentKey = "use_full_intent";
        public const string OnGoingKey = "ongoing";
        public const string SilentKey = "silent";
        public const string ActionNotificationIdKey = "action_notification_id";
        public const string ActionNotificationTagKey = "action_notification_tag";
        public const string NotificationActionId = "notification_action_id";
        public const string ColorKey = "color";
        public const string IconKey = "icon";
        public const string LargeIconKey = "large_icon";
        public const string SoundKey = "sound";
        public const string ChannelIdKey = "channel_id";
        public const string ShowWhenKey = "show_when";
        public const string BigTextStyleKey = "bigtextstyle";

        public static readonly string[] ClickActionKeys = new []
        {
            ClickActionKey,
            CategoryKey,
            GcmNotificationClickActionKey
        };

        /// <summary>
        /// Data keys which can contain the notification channel ID, ordered by precedence:
        /// The data payload ("data.channel_id") wins over the FCM notification ("android.notification.channel_id").
        /// </summary>
        public static readonly string[] ChannelIdKeys = new []
        {
            ChannelIdKey,
            GcmNotificationAndroidChannelIdKey
        };

    }
}
