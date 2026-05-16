using System;
using System.Collections.Generic;
using System.Linq;
using NCrontab;
using CalendarApp.Models;

namespace CalendarApp.Services
{
    public class CronService
    {
        public bool IsValidCronExpression(string cronExpression)
        {
            try
            {
                var schedule = CrontabSchedule.TryParse(cronExpression);
                return schedule != null;
            }
            catch
            {
                return false;
            }
        }
        
        public DateTime? GetNextOccurrence(string cronExpression, DateTime fromTime)
        {
            try
            {
                var schedule = CrontabSchedule.Parse(cronExpression);
                var next = schedule.GetNextOccurrence(fromTime);
                
                // NCronTab returns DateTime.MinValue when there's no next occurrence
                if (next == DateTime.MinValue)
                    return null;
                    
                return next;
            }
            catch
            {
                return null;
            }
        }
        
        public List<DateTime> GetNextOccurrences(string cronExpression, DateTime fromTime, int count)
        {
            var occurrences = new List<DateTime>();
            
            try
            {
                var schedule = CrontabSchedule.Parse(cronExpression);
                var currentTime = fromTime;
                
                for (int i = 0; i < count; i++)
                {
                    var next = schedule.GetNextOccurrence(currentTime);
                    if (next == DateTime.MinValue) break;
                    
                    occurrences.Add(next);
                    currentTime = next.AddSeconds(1);
                }
            }
            catch
            {
                // Return empty list if parsing fails
            }
            
            return occurrences;
        }
        
        public bool ShouldTriggerNow(CalendarEvent calendarEvent, DateTime currentTime)
        {
            if (!calendarEvent.IsActive) return false;
            
            var nextOccurrence = GetNextOccurrence(calendarEvent.CronExpression, 
                calendarEvent.LastTriggered ?? calendarEvent.CreatedAt);
            
            if (!nextOccurrence.HasValue) return false;
            
            // Check if the next occurrence is in the past or very close to current time
            // We use a 1-second tolerance to account for timing issues
            return nextOccurrence.Value <= currentTime.AddSeconds(1);
        }
        
        public string GetCronDescription(string cronExpression)
        {
            if (!IsValidCronExpression(cronExpression))
                return "Invalid CRON expression";
            
            try
            {
                // Simple description based on common patterns
                if (cronExpression.Contains("*/"))
                {
                    if (cronExpression.StartsWith("*/"))
                    {
                        var parts = cronExpression.Split(' ');
                        if (parts.Length >= 1)
                        {
                            var interval = parts[0].Substring(2);
                            if (int.TryParse(interval, out int minutes))
                            {
                                return $"Every {minutes} minutes";
                            }
                        }
                    }
                }
                
                // Check for hourly
                if (cronExpression == "0 * * * *")
                    return "Hourly";
                
                // Check for daily
                if (cronExpression.StartsWith("0 ") && cronExpression.EndsWith(" * * *"))
                    return "Daily";
                
                // Default description
                return "Custom schedule";
            }
            catch
            {
                return "Valid CRON expression";
            }
        }
    }
}