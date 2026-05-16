using System;
using System.Text.Json.Serialization;

namespace CalendarApp.Models
{
    public class CalendarEvent
    {
        [JsonPropertyName("id")]
        public Guid Id { get; set; }
        
        [JsonPropertyName("title")]
        public string Title { get; set; } = string.Empty;
        
        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;
        
        [JsonPropertyName("cronExpression")]
        public string CronExpression { get; set; } = string.Empty;
        
        [JsonPropertyName("lastTriggered")]
        public DateTime? LastTriggered { get; set; }
        
        [JsonPropertyName("createdAt")]
        public DateTime CreatedAt { get; set; }
        
        [JsonPropertyName("isActive")]
        public bool IsActive { get; set; }
        
        public CalendarEvent()
        {
            Id = Guid.NewGuid();
            CreatedAt = DateTime.UtcNow;
            IsActive = true;
        }
        
        public CalendarEvent(string title, string description, string cronExpression) : this()
        {
            Title = title;
            Description = description;
            CronExpression = cronExpression;
        }
        
        public override string ToString()
        {
            return $"{Title} (CRON: {CronExpression}) - {Description}";
        }
    }
}