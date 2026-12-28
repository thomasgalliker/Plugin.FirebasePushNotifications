using AwesomeAssertions;
using Microsoft.Extensions.Logging;
using Plugin.FirebasePushNotifications.Extensions;
using Plugin.FirebasePushNotifications.Internals;
using Plugin.FirebasePushNotifications.Model.Queues;
using Plugin.FirebasePushNotifications.Tests.Logging;
using Xunit.Abstractions;

namespace Plugin.FirebasePushNotifications.Tests.Model.Queues
{
    /// <summary>
    /// Tests <see cref="PersistentQueue{T}"/> with the event args which are queued in production.
    /// </summary>
    public sealed class PersistentQueueEventArgsTests : IDisposable
    {
        // Data payload as it was written by version 3.2.11 (Newtonsoft.Json).
        private const string DataJsonV3 =
            "\"Data\":{\"title\":\"Hello\",\"flag\":true,\"id\":42,\"google.sent_time\":1750000000000," +
            "\"ratio\":0.5,\"date\":\"2025-06-05T06:00:58Z\",\"empty\":null}";

        private readonly ITestOutputHelper testOutputHelper;
        private readonly string filePath;

        public PersistentQueueEventArgsTests(ITestOutputHelper testOutputHelper)
        {
            this.testOutputHelper = testOutputHelper;
            this.filePath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.json");
        }

        public void Dispose()
        {
            File.Delete(this.filePath);
        }

        [Fact]
        public void TryDequeue_TokenEventArgs_RestoredFromFile()
        {
            // Arrange
            this.CreateQueue<FirebasePushNotificationTokenEventArgs>()
                .Enqueue(new FirebasePushNotificationTokenEventArgs("token1"));

            // Act
            var success = this.CreateQueue<FirebasePushNotificationTokenEventArgs>().TryDequeue(out var eventArgs);

            // Assert
            success.Should().BeTrue();
            eventArgs.Token.Should().Be("token1");
        }

        [Fact]
        public void TryDequeue_DataEventArgs_RestoredFromFile()
        {
            // Arrange
            this.CreateQueue<FirebasePushNotificationDataEventArgs>()
                .Enqueue(new FirebasePushNotificationDataEventArgs(CreateData()));

            // Act
            var success = this.CreateQueue<FirebasePushNotificationDataEventArgs>().TryDequeue(out var eventArgs);

            // Assert
            success.Should().BeTrue();
            AssertData(eventArgs.Data);
        }

        [Fact]
        public void TryDequeue_ResponseEventArgs_RestoredFromFile()
        {
            // Arrange
            this.CreateQueue<FirebasePushNotificationResponseEventArgs>()
                .Enqueue(new FirebasePushNotificationResponseEventArgs(CreateData(), NotificationCategoryType.Custom));

            // Act
            var success = this.CreateQueue<FirebasePushNotificationResponseEventArgs>().TryDequeue(out var eventArgs);

            // Assert
            success.Should().BeTrue();
            eventArgs.Type.Should().Be(NotificationCategoryType.Custom);
            AssertData(eventArgs.Data);
        }

        [Fact]
        public void TryDequeue_ActionEventArgs_RestoredFromFile()
        {
            // Arrange
            var notificationAction = new NotificationAction("accept", "Accept", NotificationActionType.Foreground, "ic_ok");
            this.CreateQueue<FirebasePushNotificationActionEventArgs>()
                .Enqueue(new FirebasePushNotificationActionEventArgs(CreateData(), notificationAction, NotificationCategoryType.Custom));

            // Act
            var success = this.CreateQueue<FirebasePushNotificationActionEventArgs>().TryDequeue(out var eventArgs);

            // Assert
            success.Should().BeTrue();
            eventArgs.Action.Should().BeEquivalentTo(notificationAction);
            eventArgs.Type.Should().Be(NotificationCategoryType.Custom);
            AssertData(eventArgs.Data);
        }

        [Fact]
        public void TryDequeue_ActionEventArgsWithoutAction_RestoredFromFile()
        {
            // Arrange
            this.CreateQueue<FirebasePushNotificationActionEventArgs>()
                .Enqueue(new FirebasePushNotificationActionEventArgs(CreateData(), null, NotificationCategoryType.Dismiss));

            // Act
            var success = this.CreateQueue<FirebasePushNotificationActionEventArgs>().TryDequeue(out var eventArgs);

            // Assert
            success.Should().BeTrue();
            eventArgs.Action.Should().BeNull();
            eventArgs.Type.Should().Be(NotificationCategoryType.Dismiss);
        }

        [Fact]
        public void TryDequeue_TokenEventArgsWrittenByV3_Restored()
        {
            // Arrange
            File.WriteAllText(this.filePath, "[{\"Token\":\"token1\"}]");

            // Act
            var success = this.CreateQueue<FirebasePushNotificationTokenEventArgs>().TryDequeue(out var eventArgs);

            // Assert
            success.Should().BeTrue();
            eventArgs.Token.Should().Be("token1");
        }

        [Fact]
        public void TryDequeue_DataEventArgsWrittenByV3_Restored()
        {
            // Arrange
            File.WriteAllText(this.filePath, $"[{{{DataJsonV3}}}]");

            // Act
            var success = this.CreateQueue<FirebasePushNotificationDataEventArgs>().TryDequeue(out var eventArgs);

            // Assert
            success.Should().BeTrue();
            AssertData(eventArgs.Data);
        }

        [Fact]
        public void TryDequeue_ResponseEventArgsWrittenByV3_Restored()
        {
            // Arrange
            File.WriteAllText(this.filePath, $"[{{\"Type\":1,{DataJsonV3}}}]");

            // Act
            var success = this.CreateQueue<FirebasePushNotificationResponseEventArgs>().TryDequeue(out var eventArgs);

            // Assert
            success.Should().BeTrue();
            eventArgs.Type.Should().Be(NotificationCategoryType.Custom);
            AssertData(eventArgs.Data);
        }

        [Fact]
        public void TryDequeue_ActionEventArgsWrittenByV3_Restored()
        {
            // Arrange
            File.WriteAllText(
                this.filePath,
                "[{\"Action\":{\"id\":\"accept\",\"title\":\"Accept\",\"type\":1,\"icon\":\"ic_ok\"}," +
                $"\"Type\":1,{DataJsonV3}}}]");

            // Act
            var success = this.CreateQueue<FirebasePushNotificationActionEventArgs>().TryDequeue(out var eventArgs);

            // Assert
            success.Should().BeTrue();
            eventArgs.Action.Should().BeEquivalentTo(
                new NotificationAction("accept", "Accept", NotificationActionType.Foreground, "ic_ok"));
            eventArgs.Type.Should().Be(NotificationCategoryType.Custom);
            AssertData(eventArgs.Data);
        }

        private PersistentQueue<T> CreateQueue<T>()
        {
            ILogger<PersistentQueue<T>> logger = new TestOutputHelperLogger<PersistentQueue<T>>(this.testOutputHelper);
            return new PersistentQueue<T>(logger, new FileInfoWrapper(new FileInfo(this.filePath)));
        }

        private static IDictionary<string, object> CreateData()
        {
            return new Dictionary<string, object>
            {
                { "title", "Hello" },
                { "flag", true },
                { "id", 42 },
                { "google.sent_time", 1750000000000L },
                { "ratio", 0.5d },
                { "date", "2025-06-05T06:00:58Z" },
                { "empty", null },
            };
        }

        private static void AssertData(IDictionary<string, object> data)
        {
            data.Should().HaveCount(7);
            data["title"].Should().Be("Hello");
            data["flag"].Should().Be(true);
            data["id"].Should().BeOfType<long>().Which.Should().Be(42L);
            data["google.sent_time"].Should().BeOfType<long>().Which.Should().Be(1750000000000L);
            data["ratio"].Should().BeOfType<double>().Which.Should().Be(0.5d);
            data["date"].Should().Be("2025-06-05T06:00:58Z");
            data["empty"].Should().BeNull();

            data.TryGetString("title", out var title).Should().BeTrue();
            title.Should().Be("Hello");
            data.TryGetInt("id", out var id).Should().BeTrue();
            id.Should().Be(42);
            data.TryGetBool("flag", out var flag).Should().BeTrue();
            flag.Should().BeTrue();
        }
    }
}
