# Migrate from 3.x to 4.0

## Requirements

.NET 7 and .NET 8 are no longer supported. Update your app to .NET 9 or .NET 10 and check `SupportedOSPlatformVersion` in the .csproj file.

| Target framework | Minimum Android version | Minimum iOS version |
|------------------|-------------------------|---------------------|
| .NET 9           | 7.0 (API level 24)      | 13.0                |
| .NET 10          | 7.0 (API level 24)      | 15.0                |

## Code Changes

### Topics

The topic methods in `IFirebasePushNotification` are asynchronous and have been renamed.

| 3.x                    | 4.0                              |
|------------------------|----------------------------------|
| `SubscribeTopic`       | `await SubscribeTopicAsync`      |
| `SubscribeTopics`      | `await SubscribeTopicsAsync`     |
| `UnsubscribeTopic`     | `await UnsubscribeTopicAsync`    |
| `UnsubscribeTopics`    | `await UnsubscribeTopicsAsync`   |
| `UnsubscribeAllTopics` | `await UnsubscribeAllTopicsAsync`|

### Handle Methods

`HandleNotificationReceived`, `HandleNotificationAction`, `HandleNotificationDeleted` and `HandleTokenRefresh` in `IFirebasePushNotification` are obsolete and will be removed in 5.0.
They are only used internally. Remove all calls from your app.

### Newtonsoft.Json

This library uses System.Text.Json instead of Newtonsoft.Json.

- If your app uses Newtonsoft.Json without referencing it directly, add the NuGet package to your app.
- If your app uses `PersistentQueueFactory`, nested objects and arrays in `Data` are returned as `JsonElement` instead of `JObject` and `JArray` after an app restart.

Subscribed topics, notification categories and queued notifications stored by 3.x are still available after the update.

## Behavior Changes on Android

- **Data messages are no longer displayed.** Add a `notification` part to messages which must be visible to the user. The `NotificationReceived` event is still raised.
- **`NotificationReceived` is also raised if a notification is displayed in the foreground.** In 3.x, the notification was either displayed or the event was raised.
- **`priority` in the data payload takes precedence over the notification channel in the foreground.** Notifications with `high` or `max` are displayed, notifications with `default`, `low`, `min` or `none` are not. Without `priority`, notifications are displayed if the notification channel has high importance. A large icon is no longer sufficient, and `DefaultNotificationImportance = NotificationImportance.High` no longer affects an existing default notification channel.
- **`android.notification.channel_id` is respected.** Notifications which were displayed in the default notification channel now use the specified channel.
- **Notifications without `id` are displayed separately.** In 3.x, each notification replaced the previous one. To replace a notification, send the same `id` in the data payload or the same `android.notification.tag`.

The README describes the [notification handling behavior](../README.md#notification-handling-behavior) in detail.
