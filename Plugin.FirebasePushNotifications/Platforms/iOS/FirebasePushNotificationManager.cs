using Firebase.CloudMessaging;
using Foundation;
using Microsoft.Extensions.Logging;
using Plugin.FirebasePushNotifications.Extensions;
using Plugin.FirebasePushNotifications.Internals;
using UIKit;
using UserNotifications;

namespace Plugin.FirebasePushNotifications.Platforms
{
    /// <summary>
    /// Implementation of <see cref="IFirebasePushNotification"/>
    /// for iOS.
    /// </summary>
    [Preserve(AllMembers = true)]
    public class FirebasePushNotificationManager : FirebasePushNotificationManagerBase, IFirebasePushNotification
    {
        private const UNAuthorizationOptions AuthorizationOptions =
            UNAuthorizationOptions.Alert | UNAuthorizationOptions.Badge | UNAuthorizationOptions.Sound;

        private readonly Queue<(string Topic, bool Subscribe)> pendingTopics = new Queue<(string, bool)>();
        private readonly NotificationRateLimiter willPresentNotificationRateLimiter = new NotificationRateLimiter();
        private bool disposed;
        private MessagingDelegateImpl messagingDelegate;
        private bool isRegisteringAtAppStart;
        private bool isDequeuingPendingTopics;

        internal FirebasePushNotificationManager(
            ILogger<FirebasePushNotificationManager> logger,
            ILoggerFactory loggerFactory,
            FirebasePushNotificationOptions options,
            IPushNotificationHandler pushNotificationHandler,
            IFirebasePushNotificationPreferences preferences)
            : base(logger, loggerFactory, options, pushNotificationHandler, preferences)
        {
            this.ConfigurePlatform();
            this.SdkVersion = Firebase.Core.App.FirebaseVersion;
        }

        /// <inheritdoc />
        public string SdkVersion { get; }

        /// <inheritdoc />
        public string Token
        {
            get
            {
                var fcmToken = Firebase.CloudMessaging.Messaging.SharedInstance.FcmToken;
                if (!string.IsNullOrEmpty(fcmToken))
                {
                    return fcmToken;
                }

                fcmToken = this.preferences.Get<string>(Constants.Preferences.TokenKey);

                return fcmToken;
            }
        }

        /// <inheritdoc />
        protected override void RegisterNotificationCategoriesPlatform(NotificationCategory[] notificationCategories)
        {
            var unNotificationCategories = new List<UNNotificationCategory>();

            foreach (var notificationCategory in notificationCategories)
            {
                var notificationActions = new List<UNNotificationAction>();

                foreach (var action in notificationCategory.Actions)
                {
                    var notificationActionType = GetUNNotificationActionOptions(action.Type);
                    var notificationAction = UNNotificationAction.FromIdentifier(action.Id, action.Title, notificationActionType);
                    notificationActions.Add(notificationAction);
                }

                // Create UNNotificationCategory
                var options = notificationCategory.Type == NotificationCategoryType.Dismiss
                    ? UNNotificationCategoryOptions.CustomDismissAction
                    : UNNotificationCategoryOptions.None;

                var unNotificationCategory = UNNotificationCategory.FromIdentifier(
                    identifier: notificationCategory.CategoryId,
                    actions: notificationActions.ToArray(),
                    intentIdentifiers: Array.Empty<string>(),
                    options);
                unNotificationCategories.Add(unNotificationCategory);
            }

            // Register categories
            var notificationCategoriesSet = new NSSet<UNNotificationCategory>(unNotificationCategories.ToArray());
            UNUserNotificationCenter.Current.SetNotificationCategories(notificationCategoriesSet);
        }

        /// <inheritdoc />
        protected override void ClearNotificationCategoriesPlatform()
        {
            var categories = new NSSet<UNNotificationCategory>(Array.Empty<UNNotificationCategory>());
            UNUserNotificationCenter.Current.SetNotificationCategories(categories);
        }

        private static UNNotificationActionOptions GetUNNotificationActionOptions(NotificationActionType type)
        {
            UNNotificationActionOptions notificationActionType;

            switch (type)
            {
                case NotificationActionType.AuthenticationRequired:
                    notificationActionType = UNNotificationActionOptions.AuthenticationRequired;
                    break;
                case NotificationActionType.Destructive:
                    notificationActionType = UNNotificationActionOptions.Destructive;
                    break;
                case NotificationActionType.Foreground:
                    notificationActionType = UNNotificationActionOptions.Foreground;
                    break;
                default:
                    notificationActionType = UNNotificationActionOptions.None;
                    break;
            }

            return notificationActionType;
        }

        private void ConfigurePlatform()
        {
            this.logger.LogDebug("ConfigurePlatform");

            // ReSharper disable once ConditionIsAlwaysTrueOrFalse
            var isFirebaseAppInitialized = Firebase.Core.App.DefaultInstance != null;

            if (this.logger.IsEnabled(LogLevel.Debug))
            {
                this.logger.LogDebug($"ConfigurePlatform: isFirebaseAppInitialized={isFirebaseAppInitialized}");
            }

            if (!isFirebaseAppInitialized)
            {
                if (this.options.iOS.FirebaseOptions is not Firebase.Core.Options firebaseOptions)
                {
                    this.InitializeFirebaseAppFromServiceFile();
                }
                else
                {
                    this.InitializeFirebaseAppFromFirebaseOptions(firebaseOptions);
                }
            }

            this.CheckIfFirebaseAppInitialized();

            var firebaseMessaging = Firebase.CloudMessaging.Messaging.SharedInstance;
            firebaseMessaging.AutoInitEnabled = this.options.AutoInitEnabled;

            if (UNUserNotificationCenter.Current.Delegate != null)
            {
                this.logger.LogWarning("UNUserNotificationCenter.Current.Delegate is already set");
            }
            else
            {
                UNUserNotificationCenter.Current.Delegate = new UNUserNotificationCenterDelegateImpl(
                    this.DidReceiveNotificationResponse,
                    this.WillPresentNotification);
            }

            if (firebaseMessaging.Delegate is not MessagingDelegateImpl)
            {
                this.messagingDelegate = new MessagingDelegateImpl((_, fcmToken) => this.DidReceiveRegistrationToken(fcmToken));
                firebaseMessaging.Delegate = this.messagingDelegate;
            }

            this.RegisterForRemoteNotificationsIfPreviouslyRegistered();
        }

        /// <summary>
        /// The APNs token is not persisted by Firebase. It has to be requested at every app start,
        /// otherwise topics cannot be subscribed or unsubscribed.
        /// </summary>
        private void RegisterForRemoteNotificationsIfPreviouslyRegistered()
        {
            var token = this.preferences.Get<string>(Constants.Preferences.TokenKey);
            if (string.IsNullOrEmpty(token))
            {
                return;
            }

            this.logger.LogDebug("RegisterForRemoteNotificationsIfPreviouslyRegistered");

            this.isRegisteringAtAppStart = true;

            var application = UIApplication.SharedApplication;
            application.BeginInvokeOnMainThread(application.RegisterForRemoteNotifications);
        }

        private void InitializeFirebaseAppFromServiceFile()
        {
            this.logger.LogDebug("InitializeFirebaseAppFromServiceFile");

            try
            {
                Firebase.Core.App.Configure();
            }
            catch (Exception ex)
            {
                this.logger.LogError(ex, "InitializeFirebaseAppFromServiceFile failed with exception");
                throw;
            }
        }

        private void InitializeFirebaseAppFromFirebaseOptions(Firebase.Core.Options firebaseOptions)
        {
            this.logger.LogDebug("InitializeFirebaseAppFromFirebaseOptions");

            try
            {
                // Try to initialize Firebase from GoogleService-Info.plist.
                Firebase.Core.App.Configure(firebaseOptions);
            }
            catch (Exception ex)
            {
                var exception = Exceptions.FailedToInitializeFirebaseApp(ex);
                this.logger.LogError(exception, "InitializeFirebaseAppFromFirebaseOptions failed with exception");
                throw;
            }
        }

        private void CheckIfFirebaseAppInitialized()
        {
            var firebaseMessaging = Firebase.CloudMessaging.Messaging.SharedInstance;
            if (firebaseMessaging == null)
            {
                var exception = Exceptions.FailedToInitializeFirebaseApp();
                this.logger.LogError(exception, "CheckIfFirebaseAppInitialized");
                throw exception;
            }
        }

        /// <inheritdoc />
        public async Task RegisterForPushNotificationsAsync()
        {
            this.logger.LogDebug("RegisterForPushNotificationsAsync");

            try
            {
                if (Firebase.CloudMessaging.Messaging.SharedInstance.Delegate is not MessagingDelegateImpl)
                {
                    Firebase.CloudMessaging.Messaging.SharedInstance.Delegate = this.messagingDelegate;
                }

                Firebase.CloudMessaging.Messaging.SharedInstance.AutoInitEnabled = true;

                var (granted, error) = await UNUserNotificationCenter.Current.RequestAuthorizationAsync(AuthorizationOptions);
                if (!granted)
                {
                    this.logger.LogWarning("RegisterForPushNotificationsAsync: Push notification permission denied by user");
                }

                await MainThread.InvokeOnMainThreadAsync(() =>
                {
                    UIApplication.SharedApplication.RegisterForRemoteNotifications();
                });

                if (error != null)
                {
                    var exception = new Exception("RegisterForPushNotificationsAsync failed with exception", new NSErrorException(error));
                    this.logger.LogError(exception, exception.Message);
                    throw exception;
                }
            }
            catch (Exception ex)
            {
                this.logger.LogError(ex, "RegisterForPushNotificationsAsync failed with exception");
            }
        }

        private static bool HasApnsToken => Firebase.CloudMessaging.Messaging.SharedInstance.ApnsToken != null;

        /// <inheritdoc />
        public async Task UnregisterForPushNotificationsAsync()
        {
            this.logger.LogDebug("UnregisterForPushNotificationsAsync");

            try
            {
                Firebase.CloudMessaging.Messaging.SharedInstance.AutoInitEnabled = false;

                if (Firebase.CloudMessaging.Messaging.SharedInstance.Delegate is MessagingDelegateImpl)
                {
                    Firebase.CloudMessaging.Messaging.SharedInstance.Delegate = null;
                }

                await MainThread.InvokeOnMainThreadAsync(() =>
                {
                    UIApplication.SharedApplication.UnregisterForRemoteNotifications();
                });

                try
                {
                    await Firebase.CloudMessaging.Messaging.SharedInstance.DeleteTokenAsync();
                    Firebase.CloudMessaging.Messaging.SharedInstance.ApnsToken = null;
                }
                catch (Exception _)
                {
                    // Ignore
                }

                this.preferences.Remove(Constants.Preferences.TokenKey);
            }
            catch (Exception ex)
            {
                this.logger.LogError(ex, "UnregisterForPushNotificationsAsync failed with exception");
            }
        }

        /// <inheritdoc />
        public void RegisteredForRemoteNotifications(NSData deviceToken)
        {
            this.logger.LogDebug("RegisteredForRemoteNotifications");

            Firebase.CloudMessaging.Messaging.SharedInstance.ApnsToken = deviceToken;

            if (this.isRegisteringAtAppStart)
            {
                // Firebase already reports the FCM token at app start.
                this.isRegisteringAtAppStart = false;
                _ = this.TryDequeuePendingTopicsAsync();
                return;
            }

            this.DidReceiveRegistrationToken(Firebase.CloudMessaging.Messaging.SharedInstance.FcmToken);
        }

        /// <inheritdoc />
        public void FailedToRegisterForRemoteNotifications(NSError error)
        {
            this.isRegisteringAtAppStart = false;
            this.logger.LogError(new NSErrorException(error), "FailedToRegisterForRemoteNotifications");
        }

        /// <inheritdoc />
        public void DidReceiveRemoteNotification(NSDictionary userInfo)
        {
            this.logger.LogDebug("DidReceiveRemoteNotification");

            this.DidReceiveRemoteNotificationInternal(userInfo);
        }

        /// <inheritdoc />
        public void DidReceiveRemoteNotification(UIApplication application, NSDictionary userInfo, Action<UIBackgroundFetchResult> completionHandler)
        {
            this.logger.LogDebug("DidReceiveRemoteNotification(UIApplication, NSDictionary, Action<UIBackgroundFetchResult>)");

            // If you are receiving a notification message while your app is in the background,
            // this callback will not be fired 'till the user taps on the notification launching the application.

            // If you disable method swizzling, you'll need to call this method.
            // This lets FCM track message delivery and analytics, which is performed
            // automatically with method swizzling enabled.
            this.DidReceiveRemoteNotificationInternal(userInfo);

            completionHandler(UIBackgroundFetchResult.NewData);
        }

        private void DidReceiveRemoteNotificationInternal(NSDictionary userInfo)
        {
            Firebase.CloudMessaging.Messaging.SharedInstance.AppDidReceiveMessage(userInfo);
            var data = userInfo.GetParameters();
            this.HandleNotificationReceived(data);
        }

        private void WillPresentNotification(UNUserNotificationCenter center, UNNotification notification, Action<UNNotificationPresentationOptions> completionHandler)
        {
            if (OperatingSystem.IsIOSVersionAtLeast(18))
            {
                if (this.options.iOS.iOS18Workaround.Enabled &&
                    this.willPresentNotificationRateLimiter.HasReachedLimit(notification.Request.Identifier,
                        this.options.iOS.iOS18Workaround.WillPresentNotificationExpirationTime))
                {
                    this.logger.LogDebug(
                        $"WillPresentNotification: UNNotification.Request.Identifier \"{notification.Request.Identifier}\" " +
                        $"has reached the rate limit");
                    return;
                }
            }

            var data = notification.Request.Content.UserInfo.GetParameters();
            var notificationPresentationOptions = GetNotificationPresentationOptions(data, this.options.iOS.PresentationOptions);
            notificationPresentationOptions = this.SelectNotificationPresentationOptions(data, notificationPresentationOptions);
            this.logger.LogDebug(
                $"WillPresentNotification: UNNotification.Request.Identifier \"{notification.Request.Identifier}\", " +
                $"UNNotificationPresentationOptions={notificationPresentationOptions}");

            this.HandleNotificationReceived(data);

            completionHandler(notificationPresentationOptions);
        }

        /// <summary>
        /// Applies <see cref="FirebasePushNotificationiOSOptions.PresentationOptionsSelector"/> (if there is any).
        /// </summary>
        private UNNotificationPresentationOptions SelectNotificationPresentationOptions(IDictionary<string, object> data, UNNotificationPresentationOptions notificationPresentationOptions)
        {
            if (this.options.iOS.PresentationOptionsSelector is not { } presentationOptionsSelector)
            {
                return notificationPresentationOptions;
            }

            try
            {
                return presentationOptionsSelector(data, notificationPresentationOptions);
            }
            catch (Exception ex)
            {
                this.logger.LogError(ex, $"{nameof(FirebasePushNotificationiOSOptions.PresentationOptionsSelector)} failed with exception");
                return notificationPresentationOptions;
            }
        }

        private static UNNotificationPresentationOptions GetNotificationPresentationOptions(IDictionary<string, object> data, UNNotificationPresentationOptions notificationPresentationOptions)
        {
            var options = notificationPresentationOptions;

            var priority = GetPriorityValue(data);
            if (!string.IsNullOrEmpty(priority))
            {
                if (priority is "high" or "max")
                {
                    if (UIDevice.CurrentDevice.CheckSystemVersion(14, 0))
                    {
                        if (!options.HasFlag(UNNotificationPresentationOptions.List))
                        {
                            options |= UNNotificationPresentationOptions.List;
                        }

                        if (!options.HasFlag(UNNotificationPresentationOptions.Banner))
                        {
                            options |= UNNotificationPresentationOptions.Banner;
                        }
                    }
                    else
                    {
                        if (!options.HasFlag(UNNotificationPresentationOptions.Alert))
                        {
                            options |= UNNotificationPresentationOptions.Alert;
                        }
                    }
                }
                else if (priority is "default" or "low" or "min")
                {
                    if (UIDevice.CurrentDevice.CheckSystemVersion(14, 0))
                    {
                        if (options.HasFlag(UNNotificationPresentationOptions.List))
                        {
                            options &= ~UNNotificationPresentationOptions.List;
                        }

                        if (options.HasFlag(UNNotificationPresentationOptions.Banner))
                        {
                            options &= ~UNNotificationPresentationOptions.Banner;
                        }
                    }
                    else
                    {
                        if (options.HasFlag(UNNotificationPresentationOptions.Alert))
                        {
                            options &= ~UNNotificationPresentationOptions.Alert;
                        }
                    }
                }
            }

            return options;
        }

        private static string GetPriorityValue(IDictionary<string,object> data)
        {
            if (data.TryGetString(Constants.PriorityKey, out var priorityValue))
            {
            }
            else if (data.TryGetString(Constants.ApsPriorityKey, out priorityValue))
            {
            }

            if (!string.IsNullOrEmpty(priorityValue))
            {
                return priorityValue.ToLowerInvariant();
            }

            return null;
        }

        /// <inheritdoc />
        public async Task SubscribeTopicsAsync(string[] topics)
        {
            foreach (var topic in topics)
            {
                await this.SubscribeTopicAsync(topic);
            }
        }

        /// <inheritdoc />
        public async Task SubscribeTopicAsync(string topic)
        {
            if (topic == null)
            {
                throw new ArgumentNullException(nameof(topic), "Topic must not be null");
            }

            if (topic == string.Empty)
            {
                throw new ArgumentException("Topic must not be empty", nameof(topic));
            }

            if (!HasApnsToken)
            {
                this.logger.LogDebug($"SubscribeTopicAsync: topic=\"{topic}\" is deferred until the APNs token is available");
                this.pendingTopics.Enqueue((topic, true));
                return;
            }

            var subscribedTopics = new HashSet<string>(this.SubscribedTopics);
            if (!subscribedTopics.Contains(topic))
            {
                this.logger.LogDebug($"SubscribeTopicAsync: topic=\"{topic}\"");

                await Firebase.CloudMessaging.Messaging.SharedInstance.SubscribeAsync(topic);
                subscribedTopics.Add(topic);

                this.SubscribedTopics = subscribedTopics.ToArray();
            }
            else
            {
                this.logger.LogInformation($"SubscribeTopicAsync: skipping topic \"{topic}\"; topic is already subscribed");
            }
        }

        /// <inheritdoc />
        public async Task UnsubscribeAllTopicsAsync()
        {
            var topics = this.SubscribedTopics.ToArray();
            this.logger.LogDebug($"UnsubscribeAllTopicsAsync: topics=[{string.Join(',', topics)}]");

            if (!HasApnsToken)
            {
                this.logger.LogDebug("UnsubscribeAllTopicsAsync is deferred until the APNs token is available");
                this.pendingTopics.Clear();

                foreach (var topic in topics)
                {
                    this.pendingTopics.Enqueue((topic, false));
                }

                return;
            }

            foreach (var topic in topics)
            {
                this.logger.LogDebug($"UnsubscribeAsync: topic=\"{topic}\"");
                await Firebase.CloudMessaging.Messaging.SharedInstance.UnsubscribeAsync(topic);
            }

            this.SubscribedTopics = null;
        }

        /// <inheritdoc />
        public async Task UnsubscribeTopicsAsync(string[] topics)
        {
            if (topics == null)
            {
                throw new ArgumentNullException(nameof(topics), $"Parameter '{nameof(topics)}' must not be null");
            }

            // TODO: Improve efficiency here (move to base class maybe)
            foreach (var topic in topics)
            {
                await this.UnsubscribeTopicAsync(topic);
            }
        }

        /// <inheritdoc />
        public async Task UnsubscribeTopicAsync(string topic)
        {
            if (topic == null)
            {
                throw new ArgumentNullException(nameof(topic), "Topic must not be null");
            }

            if (topic == string.Empty)
            {
                throw new ArgumentException("Topic must not be empty", nameof(topic));
            }

            if (!HasApnsToken)
            {
                this.logger.LogDebug($"UnsubscribeTopicAsync: topic=\"{topic}\" is deferred until the APNs token is available");
                this.pendingTopics.Enqueue((topic, false));
                return;
            }

            var subscribedTopics = new HashSet<string>(this.SubscribedTopics);
            if (subscribedTopics.Contains(topic))
            {
                this.logger.LogDebug($"UnsubscribeTopicAsync: topic=\"{topic}\"");

                await Firebase.CloudMessaging.Messaging.SharedInstance.UnsubscribeAsync(topic);
                subscribedTopics.Remove(topic);

                this.SubscribedTopics = subscribedTopics.ToArray();
            }
            else
            {
                this.logger.LogInformation($"UnsubscribeTopicAsync: skipping topic \"{topic}\"; topic is not subscribed");
            }
        }

        private void DidReceiveNotificationResponse(UNUserNotificationCenter center, UNNotificationResponse response,
            Action completionHandler)
        {
            this.logger.LogDebug("DidReceiveNotificationResponse");

            var data = response.Notification.Request.Content.UserInfo.GetParameters();

            NotificationCategoryType notificationCategoryType;

            if (response.IsCustomAction)
            {
                notificationCategoryType = NotificationCategoryType.Custom;
            }
            else if (response.IsDismissAction)
            {
                notificationCategoryType = NotificationCategoryType.Dismiss;
            }
            else
            {
                notificationCategoryType = NotificationCategoryType.Default;
            }

            const string defaultActionIdentifier = "com.apple.UNNotificationDefaultActionIdentifier";
            var actionIdentifier =
                string.Equals(response.ActionIdentifier, defaultActionIdentifier, StringComparison.InvariantCultureIgnoreCase)
                    ? null
                    : response.ActionIdentifier;

            if (string.IsNullOrEmpty(actionIdentifier))
            {
                this.HandleNotificationOpened(data, notificationCategoryType);
            }
            else
            {
                var categoryIdentifier = response.Notification.Request.Content.CategoryIdentifier;
                this.HandleNotificationAction(data, categoryIdentifier, actionIdentifier, notificationCategoryType);
            }

            // Inform caller it has been handled
            completionHandler();
        }

        private void DidReceiveRegistrationToken(string fcmToken)
        {
            this.logger.LogDebug("DidReceiveRegistrationToken");

            // Note that this callback will be fired everytime a new token is generated,
            // including the first time a token is received.

            if (string.IsNullOrEmpty(fcmToken))
            {
                return;
            }

            this.HandleTokenRefresh(fcmToken);

            _ = this.TryDequeuePendingTopicsAsync();
        }

        private async Task TryDequeuePendingTopicsAsync()
        {
            if (!HasApnsToken || this.isDequeuingPendingTopics)
            {
                return;
            }

            this.isDequeuingPendingTopics = true;

            try
            {
                while (this.pendingTopics.TryDequeue(out var pendingTopic))
                {
                    if (pendingTopic.Subscribe)
                    {
                        await this.SubscribeTopicAsync(pendingTopic.Topic);
                    }
                    else
                    {
                        await this.UnsubscribeTopicAsync(pendingTopic.Topic);
                    }
                }
            }
            finally
            {
                this.isDequeuingPendingTopics = false;
            }
        }

        /// <inheritdoc />
        protected override void ClearAllNotificationsPlatform()
        {
            // Remove all delivered notifications
            UNUserNotificationCenter.Current.RemoveAllDeliveredNotifications();
        }

        /// <inheritdoc />
        public void RemoveNotification(string tag, int id)
        {
            this.RemoveNotification(id);
        }

        /// <inheritdoc />
        public async void RemoveNotification(int id)
        {
            const string notificationIdKey = "id";
            var deliveredNotifications = await UNUserNotificationCenter.Current.GetDeliveredNotificationsAsync();
            var deliveredNotificationsMatches = deliveredNotifications
                .Where(u => $"{u.Request.Content.UserInfo[notificationIdKey]}".Equals($"{id}"))
                .Select(s => s.Request.Identifier)
                .ToArray();

            if (deliveredNotificationsMatches.Length > 0)
            {
                UNUserNotificationCenter.Current.RemoveDeliveredNotifications(deliveredNotificationsMatches);
            }
        }

        /// <inheritdoc />
        protected override void Dispose(bool disposing)
        {
            if (!this.disposed)
            {
                if (disposing)
                {
                    if (UNUserNotificationCenter.Current.Delegate is UNUserNotificationCenterDelegateImpl)
                    {
                        UNUserNotificationCenter.Current.Delegate = null;
                    }

                    if (Firebase.CloudMessaging.Messaging.SharedInstance.Delegate is MessagingDelegateImpl)
                    {
                        Firebase.CloudMessaging.Messaging.SharedInstance.Delegate = null;
                    }
                }

                this.disposed = true;
            }
        }
    }
}