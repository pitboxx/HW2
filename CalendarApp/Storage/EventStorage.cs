using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using CalendarApp.Models;

namespace CalendarApp.Storage
{
    public class EventStorage
    {
        private readonly string _storagePath;
        private readonly JsonSerializerOptions _jsonOptions;
        
        public EventStorage(string storagePath = "events.json")
        {
            _storagePath = storagePath;
            _jsonOptions = new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNameCaseInsensitive = true
            };
        }
        
        public async Task<List<CalendarEvent>> LoadEventsAsync()
        {
            if (!File.Exists(_storagePath))
            {
                return new List<CalendarEvent>();
            }
            
            try
            {
                var json = await File.ReadAllTextAsync(_storagePath);
                var events = JsonSerializer.Deserialize<List<CalendarEvent>>(json, _jsonOptions);
                return events ?? new List<CalendarEvent>();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading events: {ex.Message}");
                return new List<CalendarEvent>();
            }
        }
        
        public async Task SaveEventsAsync(List<CalendarEvent> events)
        {
            try
            {
                var json = JsonSerializer.Serialize(events, _jsonOptions);
                await File.WriteAllTextAsync(_storagePath, json);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error saving events: {ex.Message}");
                throw;
            }
        }
        
        public async Task AddEventAsync(CalendarEvent calendarEvent)
        {
            var events = await LoadEventsAsync();
            events.Add(calendarEvent);
            await SaveEventsAsync(events);
        }
        
        public async Task UpdateEventAsync(CalendarEvent updatedEvent)
        {
            var events = await LoadEventsAsync();
            var index = events.FindIndex(e => e.Id == updatedEvent.Id);
            
            if (index >= 0)
            {
                events[index] = updatedEvent;
                await SaveEventsAsync(events);
            }
        }
        
        public async Task DeleteEventAsync(Guid eventId)
        {
            var events = await LoadEventsAsync();
            events.RemoveAll(e => e.Id == eventId);
            await SaveEventsAsync(events);
        }
        
        public async Task<List<CalendarEvent>> GetActiveEventsAsync()
        {
            var events = await LoadEventsAsync();
            return events.FindAll(e => e.IsActive);
        }
    }
}