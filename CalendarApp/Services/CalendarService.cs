using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CalendarApp.Models;
using CalendarApp.Storage;

namespace CalendarApp.Services
{
    public class CalendarService
    {
        private readonly EventStorage _storage;
        private readonly CronService _cronService;
        private Timer? _checkTimer;
        private bool _isRunning;
        
        public event EventHandler<CalendarEvent>? EventTriggered;
        
        public CalendarService(EventStorage storage, CronService cronService)
        {
            _storage = storage;
            _cronService = cronService;
        }
        
        public void StartChecking(int intervalSeconds = 10)
        {
            if (_isRunning) return;
            
            _isRunning = true;
            Console.WriteLine($"Calendar service started. Checking events every {intervalSeconds} seconds.");
            
            // Check immediately on start
            Task.Run(() => CheckEventsAsync());
            
            // Set up periodic checking
            _checkTimer = new Timer(
                _ => CheckEventsAsync().Wait(),
                null,
                TimeSpan.FromSeconds(intervalSeconds),
                TimeSpan.FromSeconds(intervalSeconds)
            );
        }
        
        public void StopChecking()
        {
            _isRunning = false;
            _checkTimer?.Dispose();
            Console.WriteLine("Calendar service stopped.");
        }
        
        private async Task CheckEventsAsync()
        {
            if (!_isRunning) return;
            
            try
            {
                var activeEvents = await _storage.GetActiveEventsAsync();
                var currentTime = DateTime.UtcNow;
                
                foreach (var calendarEvent in activeEvents)
                {
                    if (_cronService.ShouldTriggerNow(calendarEvent, currentTime))
                    {
                        await TriggerEventAsync(calendarEvent);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error checking events: {ex.Message}");
            }
        }
        
        private async Task TriggerEventAsync(CalendarEvent calendarEvent)
        {
            try
            {
                // Update last triggered time
                calendarEvent.LastTriggered = DateTime.UtcNow;
                await _storage.UpdateEventAsync(calendarEvent);
                
                // Notify via console
                Console.WriteLine($"\n=== EVENT NOTIFICATION ===");
                Console.WriteLine($"Time: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                Console.WriteLine($"Event: {calendarEvent.Title}");
                Console.WriteLine($"Description: {calendarEvent.Description}");
                Console.WriteLine($"CRON: {calendarEvent.CronExpression}");
                
                var nextOccurrence = _cronService.GetNextOccurrence(calendarEvent.CronExpression, DateTime.UtcNow);
                Console.WriteLine($"Next occurrence: {(nextOccurrence.HasValue ? nextOccurrence.Value.ToString("yyyy-MM-dd HH:mm:ss") : "None")}");
                Console.WriteLine("=========================\n");
                
                // Raise event for external handlers
                EventTriggered?.Invoke(this, calendarEvent);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error triggering event '{calendarEvent.Title}': {ex.Message}");
            }
        }
        
        public async Task<List<CalendarEvent>> GetAllEventsAsync()
        {
            return await _storage.LoadEventsAsync();
        }
        
        public async Task<CalendarEvent> AddEventAsync(string title, string description, string cronExpression)
        {
            if (!_cronService.IsValidCronExpression(cronExpression))
            {
                throw new ArgumentException("Invalid CRON expression");
            }
            
            var calendarEvent = new CalendarEvent(title, description, cronExpression);
            await _storage.AddEventAsync(calendarEvent);
            
            Console.WriteLine($"Event added: {calendarEvent.Title} (ID: {calendarEvent.Id})");
            return calendarEvent;
        }
        
        public async Task<bool> RemoveEventAsync(Guid eventId)
        {
            try
            {
                await _storage.DeleteEventAsync(eventId);
                Console.WriteLine($"Event removed: {eventId}");
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error removing event: {ex.Message}");
                return false;
            }
        }
        
        public async Task<List<CalendarEvent>> GetUpcomingEventsAsync(int count = 5)
        {
            var events = await _storage.GetActiveEventsAsync();
            var currentTime = DateTime.UtcNow;
            var upcomingEvents = new List<(CalendarEvent Event, DateTime NextOccurrence)>();
            
            foreach (var calendarEvent in events)
            {
                var next = _cronService.GetNextOccurrence(calendarEvent.CronExpression, currentTime);
                if (next.HasValue)
                {
                    upcomingEvents.Add((calendarEvent, next.Value));
                }
            }
            
            upcomingEvents.Sort((a, b) => a.NextOccurrence.CompareTo(b.NextOccurrence));
            
            var result = new List<CalendarEvent>();
            for (int i = 0; i < Math.Min(count, upcomingEvents.Count); i++)
            {
                result.Add(upcomingEvents[i].Event);
            }
            
            return result;
        }
        
        // Вот сейчас я редактирую здесь! - Добавление метода обновления события
        public async Task<bool> UpdateEventAsync(Guid eventId, string? newTitle = null, string? newDescription = null, string? newCronExpression = null, bool? newIsActive = null)
        {
            try
            {
                var events = await _storage.LoadEventsAsync();
                var eventToUpdate = events.Find(e => e.Id == eventId);
                
                if (eventToUpdate == null)
                {
                    Console.WriteLine($"Event with ID {eventId} not found.");
                    return false;
                }
                
                // Validate new CRON expression if provided
                if (newCronExpression != null && !_cronService.IsValidCronExpression(newCronExpression))
                {
                    Console.WriteLine("Invalid CRON expression. Update cancelled.");
                    return false;
                }
                
                // Update fields if new values provided
                if (newTitle != null)
                    eventToUpdate.Title = newTitle;
                    
                if (newDescription != null)
                    eventToUpdate.Description = newDescription;
                    
                if (newCronExpression != null)
                    eventToUpdate.CronExpression = newCronExpression;
                    
                if (newIsActive.HasValue)
                    eventToUpdate.IsActive = newIsActive.Value;
                
                await _storage.UpdateEventAsync(eventToUpdate);
                Console.WriteLine($"Event '{eventToUpdate.Title}' updated successfully.");
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error updating event: {ex.Message}");
                return false;
            }
        }
        
        public void PrintEventDetails(CalendarEvent calendarEvent)
        {
            Console.WriteLine($"\n--- Event Details ---");
            Console.WriteLine($"ID: {calendarEvent.Id}");
            Console.WriteLine($"Title: {calendarEvent.Title}");
            Console.WriteLine($"Description: {calendarEvent.Description}");
            Console.WriteLine($"CRON: {calendarEvent.CronExpression}");
            Console.WriteLine($"Description: {_cronService.GetCronDescription(calendarEvent.CronExpression)}");
            Console.WriteLine($"Created: {calendarEvent.CreatedAt:yyyy-MM-dd HH:mm:ss}");
            Console.WriteLine($"Last triggered: {(calendarEvent.LastTriggered.HasValue ? calendarEvent.LastTriggered.Value.ToString("yyyy-MM-dd HH:mm:ss") : "Never")}");
            Console.WriteLine($"Active: {calendarEvent.IsActive}");
            
            var nextOccurrence = _cronService.GetNextOccurrence(calendarEvent.CronExpression, DateTime.UtcNow);
            if (nextOccurrence.HasValue)
            {
                Console.WriteLine($"Next occurrence: {nextOccurrence.Value:yyyy-MM-dd HH:mm:ss}");
            }
            Console.WriteLine("-------------------\n");
        }
    }
}