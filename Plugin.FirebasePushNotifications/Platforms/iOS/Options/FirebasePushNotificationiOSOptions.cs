using System.Diagnostics;
using Firebase.Core;
using UserNotifications;

namespace Plugin.FirebasePushNotifications.Platforms
{
    public class FirebasePushNotificationiOSOptions
    {
        /// <summary>
        /// This property can be used to configure Firebase programmatically.
        /// By default, this property is <c>null</c> which means,
        /// the GoogleService-Info.plist file with build action BundleResource
        /// is used to configure Firebase.
        /// </summary>
        public Firebase.Core.Options FirebaseOptions { get; set; }

        /// <summary>
        /// The default presentation options used if app runs in foreground mode
        /// and the notification message does not contain the priority flag.
        /// </summary>
        public UNNotificationPresentationOptions PresentationOptions { get; set; } = UNNotificationPresentationOptions.None;

        /// <summary>
        /// Decides for each notification received in foreground mode how it is presented.
        /// The parameters are the notification data and the presentation options calculated
        /// from <see cref="PresentationOptions"/> and the priority flag.
        /// The returned presentation options are used to present the notification.
        /// Default: <c>null</c> (the calculated presentation options are used).
        /// </summary>
        /// <remarks>
        /// The selector is called on the main thread and must return quickly.
        /// It is also called for local notifications.
        /// If it throws an exception, the calculated presentation options are used.
        /// </remarks>
        /// <example>
        /// Display all notifications which do not contain a priority flag:
        /// <code>
        /// o.iOS.PresentationOptionsSelector = (data, presentationOptions) =>
        ///     data.ContainsKey("priority")
        ///         ? presentationOptions
        ///         : UNNotificationPresentationOptions.List | UNNotificationPresentationOptions.Banner;
        /// </code>
        /// </example>
        public Func<IDictionary<string, object>, UNNotificationPresentationOptions, UNNotificationPresentationOptions> PresentationOptionsSelector { get; set; }

        /// <summary>
        /// Workaround for
        /// https://github.com/thomasgalliker/Plugin.FirebasePushNotifications/issues/70
        /// </summary>
        public iOS18Workaround iOS18Workaround { get; private set; } = new iOS18Workaround();
    }

    /// <summary>
    /// Workaround for
    /// https://github.com/thomasgalliker/Plugin.FirebasePushNotifications/issues/70
    /// </summary>
    public class iOS18Workaround
    {
        /// <summary>
        /// Enables/disables the workaround for duplicate notifications on iOS 18.
        /// </summary>
        public bool Enabled { get; set; } = true;

        /// <summary>
        /// Defines the interval between identical UNNotification.Request.Identifiers,
        /// treating them as duplicates if they occur within this time frame.
        /// Default: 3 seconds
        /// </summary>
        public TimeSpan WillPresentNotificationExpirationTime { get; set; }
            = Debugger.IsAttached ? TimeSpan.FromMinutes(1) : TimeSpan.FromSeconds(3);
    }
}