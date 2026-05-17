// Вот сейчас я редактирую здесь! - Создание модульных тестов для EventStorage
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using CalendarApp.Models;
using CalendarApp.Storage;
using Xunit;

namespace CalendarApp.Tests.Storage
{
    public class EventStorageTests
    {
        private string GetTempFilePath()
        {
            return Path.Combine(Path.GetTempPath(), $"test_events_{Guid.NewGuid()}.json");
        }

        [Fact]
        public async Task LoadEventsAsync_ShouldReturnEmptyList_WhenFileDoesNotExist()
        {
            // Arrange
            var tempFile = GetTempFilePath();
            var storage = new EventStorage(tempFile);

            // Act
            var events = await storage.LoadEventsAsync();

            // Assert
            Assert.NotNull(events);
            Assert.Empty(events);

            // Cleanup
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }

        [Fact]
        public async Task LoadEventsAsync_ShouldReturnEvents_WhenFileExists()
        {
            // Arrange
            var tempFile = GetTempFilePath();
            var storage = new EventStorage(tempFile);
            var expectedEvents = new List<CalendarEvent>
            {
                new CalendarEvent { Id = Guid.NewGuid(), Title = "Test Event 1", CronExpression = "0 0 * * *" },
                new CalendarEvent { Id = Guid.NewGuid(), Title = "Test Event 2", CronExpression = "0 12 * * *" }
            };

            await storage.SaveEventsAsync(expectedEvents);

            // Act
            var loadedEvents = await storage.LoadEventsAsync();

            // Assert
            Assert.NotNull(loadedEvents);
            Assert.Equal(expectedEvents.Count, loadedEvents.Count);
            Assert.Equal(expectedEvents[0].Title, loadedEvents[0].Title);
            Assert.Equal(expectedEvents[1].Title, loadedEvents[1].Title);

            // Cleanup
            File.Delete(tempFile);
        }

        [Fact]
        public async Task LoadEventsAsync_ShouldReturnEmptyList_WhenFileIsCorrupted()
        {
            // Arrange
            var tempFile = GetTempFilePath();
            await File.WriteAllTextAsync(tempFile, "invalid json content");
            var storage = new EventStorage(tempFile);

            // Act
            var events = await storage.LoadEventsAsync();

            // Assert
            Assert.NotNull(events);
            Assert.Empty(events);

            // Cleanup
            File.Delete(tempFile);
        }

        [Fact]
        public async Task SaveEventsAsync_ShouldCreateFileWithEvents()
        {
            // Arrange
            var tempFile = GetTempFilePath();
            var storage = new EventStorage(tempFile);
            var events = new List<CalendarEvent>
            {
                new CalendarEvent { Id = Guid.NewGuid(), Title = "Save Test", CronExpression = "0 0 * * *", IsActive = true }
            };

            // Act
            await storage.SaveEventsAsync(events);

            // Assert
            Assert.True(File.Exists(tempFile));
            var fileContent = await File.ReadAllTextAsync(tempFile);
            Assert.Contains("Save Test", fileContent);
            Assert.Contains("0 0 * * *", fileContent);

            // Cleanup
            File.Delete(tempFile);
        }

        [Fact]
        public async Task AddEventAsync_ShouldAddEventToStorage()
        {
            // Arrange
            var tempFile = GetTempFilePath();
            var storage = new EventStorage(tempFile);
            var newEvent = new CalendarEvent
            {
                Id = Guid.NewGuid(),
                Title = "New Event",
                Description = "Test Description",
                CronExpression = "0 0 * * *",
                IsActive = true
            };

            // Act
            await storage.AddEventAsync(newEvent);
            var allEvents = await storage.LoadEventsAsync();

            // Assert
            Assert.Single(allEvents);
            Assert.Equal(newEvent.Id, allEvents[0].Id);
            Assert.Equal(newEvent.Title, allEvents[0].Title);
            Assert.Equal(newEvent.Description, allEvents[0].Description);

            // Cleanup
            File.Delete(tempFile);
        }

        [Fact]
        public async Task UpdateEventAsync_ShouldUpdateExistingEvent()
        {
            // Arrange
            var tempFile = GetTempFilePath();
            var storage = new EventStorage(tempFile);
            var originalEvent = new CalendarEvent
            {
                Id = Guid.NewGuid(),
                Title = "Original Title",
                Description = "Original Description",
                CronExpression = "0 0 * * *",
                IsActive = true
            };

            await storage.AddEventAsync(originalEvent);

            var updatedEvent = new CalendarEvent
            {
                Id = originalEvent.Id, // Same ID
                Title = "Updated Title",
                Description = "Updated Description",
                CronExpression = "0 12 * * *",
                IsActive = false
            };

            // Act
            await storage.UpdateEventAsync(updatedEvent);
            var allEvents = await storage.LoadEventsAsync();

            // Assert
            Assert.Single(allEvents);
            Assert.Equal(updatedEvent.Title, allEvents[0].Title);
            Assert.Equal(updatedEvent.Description, allEvents[0].Description);
            Assert.Equal(updatedEvent.CronExpression, allEvents[0].CronExpression);
            Assert.Equal(updatedEvent.IsActive, allEvents[0].IsActive);

            // Cleanup
            File.Delete(tempFile);
        }

        [Fact]
        public async Task UpdateEventAsync_ShouldDoNothing_WhenEventNotFound()
        {
            // Arrange
            var tempFile = GetTempFilePath();
            var storage = new EventStorage(tempFile);
            var existingEvent = new CalendarEvent
            {
                Id = Guid.NewGuid(),
                Title = "Existing Event",
                CronExpression = "0 0 * * *"
            };

            await storage.AddEventAsync(existingEvent);

            var nonExistentEvent = new CalendarEvent
            {
                Id = Guid.NewGuid(), // Different ID
                Title = "Non-existent Event",
                CronExpression = "0 12 * * *"
            };

            // Act
            await storage.UpdateEventAsync(nonExistentEvent);
            var allEvents = await storage.LoadEventsAsync();

            // Assert
            Assert.Single(allEvents);
            Assert.Equal(existingEvent.Title, allEvents[0].Title);
            Assert.Equal(existingEvent.CronExpression, allEvents[0].CronExpression);

            // Cleanup
            File.Delete(tempFile);
        }

        [Fact]
        public async Task DeleteEventAsync_ShouldRemoveEventFromStorage()
        {
            // Arrange
            var tempFile = GetTempFilePath();
            var storage = new EventStorage(tempFile);
            var event1 = new CalendarEvent { Id = Guid.NewGuid(), Title = "Event 1", CronExpression = "0 0 * * *" };
            var event2 = new CalendarEvent { Id = Guid.NewGuid(), Title = "Event 2", CronExpression = "0 12 * * *" };

            await storage.AddEventAsync(event1);
            await storage.AddEventAsync(event2);

            // Act
            await storage.DeleteEventAsync(event1.Id);
            var remainingEvents = await storage.LoadEventsAsync();

            // Assert
            Assert.Single(remainingEvents);
            Assert.Equal(event2.Id, remainingEvents[0].Id);
            Assert.Equal(event2.Title, remainingEvents[0].Title);

            // Cleanup
            File.Delete(tempFile);
        }

        [Fact]
        public async Task DeleteEventAsync_ShouldDoNothing_WhenEventNotFound()
        {
            // Arrange
            var tempFile = GetTempFilePath();
            var storage = new EventStorage(tempFile);
            var existingEvent = new CalendarEvent
            {
                Id = Guid.NewGuid(),
                Title = "Existing Event",
                CronExpression = "0 0 * * *"
            };

            await storage.AddEventAsync(existingEvent);
            var nonExistentId = Guid.NewGuid();

            // Act
            await storage.DeleteEventAsync(nonExistentId);
            var allEvents = await storage.LoadEventsAsync();

            // Assert
            Assert.Single(allEvents);
            Assert.Equal(existingEvent.Id, allEvents[0].Id);

            // Cleanup
            File.Delete(tempFile);
        }

        [Fact]
        public async Task GetActiveEventsAsync_ShouldReturnOnlyActiveEvents()
        {
            // Arrange
            var tempFile = GetTempFilePath();
            var storage = new EventStorage(tempFile);
            var activeEvent1 = new CalendarEvent { Id = Guid.NewGuid(), Title = "Active 1", CronExpression = "0 0 * * *", IsActive = true };
            var activeEvent2 = new CalendarEvent { Id = Guid.NewGuid(), Title = "Active 2", CronExpression = "0 12 * * *", IsActive = true };
            var inactiveEvent = new CalendarEvent { Id = Guid.NewGuid(), Title = "Inactive", CronExpression = "0 18 * * *", IsActive = false };

            await storage.AddEventAsync(activeEvent1);
            await storage.AddEventAsync(activeEvent2);
            await storage.AddEventAsync(inactiveEvent);

            // Act
            var activeEvents = await storage.GetActiveEventsAsync();

            // Assert
            Assert.Equal(2, activeEvents.Count);
            Assert.All(activeEvents, e => Assert.True(e.IsActive));
            Assert.Contains(activeEvents, e => e.Title == "Active 1");
            Assert.Contains(activeEvents, e => e.Title == "Active 2");
            Assert.DoesNotContain(activeEvents, e => e.Title == "Inactive");

            // Cleanup
            File.Delete(tempFile);
        }

        [Fact]
        public async Task GetActiveEventsAsync_ShouldReturnEmptyList_WhenNoActiveEvents()
        {
            // Arrange
            var tempFile = GetTempFilePath();
            var storage = new EventStorage(tempFile);
            var inactiveEvent1 = new CalendarEvent { Id = Guid.NewGuid(), Title = "Inactive 1", CronExpression = "0 0 * * *", IsActive = false };
            var inactiveEvent2 = new CalendarEvent { Id = Guid.NewGuid(), Title = "Inactive 2", CronExpression = "0 12 * * *", IsActive = false };

            await storage.AddEventAsync(inactiveEvent1);
            await storage.AddEventAsync(inactiveEvent2);

            // Act
            var activeEvents = await storage.GetActiveEventsAsync();

            // Assert
            Assert.Empty(activeEvents);

            // Cleanup
            File.Delete(tempFile);
        }
    }
}