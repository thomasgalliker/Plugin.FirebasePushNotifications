#if ANDROID
using Android.App;
using Android.Content;
using Plugin.FirebasePushNotifications.Platforms;
#endif

#if IOS
using Foundation;
using UIKit;
#endif

using Microsoft.Extensions.Logging;

namespace Plugin.FirebasePushNotifications
{
    [Preserve(AllMembers = true)]
    public interface IFirebasePushNotification
    {
        private const string HandleMethodObsoleteMessage =
            "This method is only intended for internal use. It will be removed from IFirebasePushNotification in version 5.0.";

        /// <summary>
        /// Gets the singleton instance of <see cref="IFirebasePushNotification"/>.
        /// </summary>
        public static IFirebasePushNotification Current => CrossFirebasePushNotification.Current;

        /// <summary>
        /// Gets the version of the underlying Firebase SDK.
        /// </summary>
        string SdkVersion { get; }

        /// <summary>
        /// Clears all queues (if any exist).
        /// </summary>
        /// <remarks>
        /// This is usually done when the content in the queues is no longer needed,
        /// e.g. when the user is logged-out or if the queued data has become outdated.
        /// </remarks>
        void ClearQueues();

        /// <summary>
        /// Processes a received notification and raises <see cref="NotificationReceived"/>.
        /// </summary>
        /// <remarks>
        /// This method is only intended for internal use. It will be removed from this interface in version 5.0.
        /// </remarks>
        [Obsolete(HandleMethodObsoleteMessage)]
        void HandleNotificationReceived(IDictionary<string, object> data);

        /// <summary>
        /// Processes a tapped notification action and raises <see cref="NotificationAction"/>.
        /// </summary>
        /// <remarks>
        /// This method is only intended for internal use. It will be removed from this interface in version 5.0.
        /// </remarks>
        [Obsolete(HandleMethodObsoleteMessage)]
        void HandleNotificationAction(IDictionary<string, object> data, string categoryId, string actionId, NotificationCategoryType notificationCategoryType);

        /// <summary>
        /// Processes a deleted notification and raises <see cref="NotificationDeleted"/>.
        /// </summary>
        /// <remarks>
        /// This method is only intended for internal use. It will be removed from this interface in version 5.0.
        /// </remarks>
        [Obsolete(HandleMethodObsoleteMessage)]
        void HandleNotificationDeleted(IDictionary<string, object> data);

        /// <summary>
        /// Stores the new token and raises <see cref="TokenRefreshed"/>.
        /// </summary>
        /// <remarks>
        /// This method is only intended for internal use. It will be removed from this interface in version 5.0.
        /// </remarks>
        [Obsolete(HandleMethodObsoleteMessage)]
        void HandleTokenRefresh(string token);

#if ANDROID
        /// <summary>
        /// ProcessIntent is called OnCreate and OnNewIntent in order to check
        /// for incoming push/local notifications.
        /// This method is automatically called when you add
        /// <see cref="MauiAppBuilderExtensions.UseFirebasePushNotifications"/>
        /// to your MauiProgram startup.
        /// </summary>
        void ProcessIntent(Activity activity, Intent intent);

        /// <summary>
        /// The notification builder receives notification data, modifies notification messages,
        /// customizes notification feedback and provides user actions.
        /// Default: The <see cref="INotificationBuilder"/> registered in the service collection.
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is <c>null</c>.</exception>
        public INotificationBuilder NotificationBuilder { get; set; }
#endif

#if IOS
        void RegisteredForRemoteNotifications(NSData deviceToken);

        void FailedToRegisterForRemoteNotifications(NSError error);

        void DidReceiveRemoteNotification(NSDictionary userInfo);

        void DidReceiveRemoteNotification(UIApplication application, NSDictionary userInfo, Action<UIBackgroundFetchResult> completionHandler);
#endif

        /// <summary>
        /// Returns all registered notification categories.
        /// </summary>
        NotificationCategory[] NotificationCategories { get; }

        /// <summary>
        /// Registers the list notification categories <paramref name="notificationCategories"/>.
        /// </summary>
        /// <remarks>
        /// All registered notification categories will be replaced
        /// with the given <paramref name="notificationCategories"/>.
        /// </remarks>
        void RegisterNotificationCategories(NotificationCategory[] notificationCategories);

        /// <summary>
        /// Clears all notification categories.
        /// </summary>
        void ClearNotificationCategories();

        /// <summary>
        /// Get all subscribed topics.
        /// </summary>
        string[] SubscribedTopics { get; }

        /// <summary>
        /// Subscribe to <paramref name="topic"/>.
        /// </summary>
        Task SubscribeTopicAsync(string topic);

        /// <summary>
        /// Subscribe to list of <paramref name="topics"/>.
        /// </summary>
        Task SubscribeTopicsAsync(string[] topics);

        /// <summary>
        /// Unsubscribe from <paramref name="topic"/>.
        /// </summary>
        Task UnsubscribeTopicAsync(string topic);

        /// <summary>
        /// Unsubscribe from list of <paramref name="topics"/>.
        /// </summary>
        Task UnsubscribeTopicsAsync(string[] topics);

        /// <summary>
        /// Unsubscribe all topics.
        /// </summary>
        Task UnsubscribeAllTopicsAsync();

        /// <summary>
        /// Register for push notifications.
        /// </summary>
        Task RegisterForPushNotificationsAsync();

        /// <summary>
        /// Unregister push notifications.
        /// </summary>
        Task UnregisterForPushNotificationsAsync(); // TODO: Clear all preferences when unregistering from push notification!

        /// <summary>
        /// The notification handler is an extension point where notification messages are sent to.
        /// </summary>
        IPushNotificationHandler NotificationHandler { get; set; }

        /// <summary>
        /// Event triggered when token is refreshed.
        /// </summary>
        event EventHandler<FirebasePushNotificationTokenEventArgs> TokenRefreshed;

        /// <summary>
        /// Event triggered when a notification is opened.
        /// </summary>
        event EventHandler<FirebasePushNotificationResponseEventArgs> NotificationOpened;

        /// <summary>
        /// Event triggered when a notification is opened by tapping an action.
        /// </summary>
        event EventHandler<FirebasePushNotificationActionEventArgs> NotificationAction;

        /// <summary>
        /// Event triggered when a notification is received.
        /// </summary>
        event EventHandler<FirebasePushNotificationDataEventArgs> NotificationReceived;

        /// <summary>
        /// Event triggered when a notification is deleted.
        /// </summary>
        event EventHandler<FirebasePushNotificationDataEventArgs> NotificationDeleted;

        /// <summary>
        /// The push notification token.
        /// </summary>
        string Token { get; }

        /// <summary>
        /// Clear all notifications.
        /// </summary>
        void ClearAllNotifications();

        /// <summary>
        /// Remove specific id notification.
        /// </summary>
        void RemoveNotification(int id);

        /// <summary>
        /// Remove specific id and tag notification.
        /// </summary>
        void RemoveNotification(string tag, int id);
    }
}
