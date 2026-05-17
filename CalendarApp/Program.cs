using System;
using System.Threading;
using System.Threading.Tasks;
using CalendarApp.Models;
using CalendarApp.Services;
using CalendarApp.Storage;

namespace CalendarApp
{
    class Program
    {
        private static CalendarService? _calendarService;
        private static EventStorage? _storage;
        private static CronService? _cronService;
        private static bool _running = true;
        
        static async Task Main(string[] args)
        {
            Console.WriteLine("=== Calendar Application with CRON Events ===");
            Console.WriteLine("Events are stored in events.json file");
            Console.WriteLine("Notifications will appear in console when events trigger\n");
            
            // Initialize services
            _storage = new EventStorage();
            _cronService = new CronService();
            _calendarService = new CalendarService(_storage, _cronService);
            
            // Вот сейчас я редактирую здесь! - Добавление обработки уведомлений о событиях
            _calendarService.EventTriggered += OnEventTriggered;
            
            // Start the calendar service (checks every 10 seconds)
            _calendarService.StartChecking(10);
            
            // Add some sample events if none exist
            await AddSampleEventsIfNeeded();
            
            // Main menu loop
            while (_running)
            {
                PrintMenu();
                var input = Console.ReadLine();
                
                switch (input)
                {
                    case "1":
                        await ListEvents();
                        break;
                    case "2":
                        await AddEvent();
                        break;
                    case "3":
                        await RemoveEvent();
                        break;
                    case "4":
                        await ViewUpcomingEvents();
                        break;
                    case "5":
                        TestCronExpression();
                        break;
                    case "6":
                        await AddSampleEvents();
                        break;
                    // Вот сейчас я редактирую здесь! - Добавление новой команды редактирования события
                    case "7":
                        await EditEvent();
                        break;
                    case "0":
                        Exit();
                        break;
                    case "help":
                        PrintHelp();
                        break;
                    default:
                        Console.WriteLine("Unknown command. Type 'help' for available commands.\n");
                        break;
                }
            }
        }
        
        static void PrintMenu()
        {
            Console.WriteLine("\n=== Main Menu ===");
            Console.WriteLine("1. List all events");
            Console.WriteLine("2. Add new event");
            Console.WriteLine("3. Remove event");
            Console.WriteLine("4. View upcoming events");
            Console.WriteLine("5. Test CRON expression");
            Console.WriteLine("6. Add sample events");
            // Вот сейчас я редактирую здесь! - Добавление пункта меню для редактирования событий
            Console.WriteLine("7. Edit event");
            Console.WriteLine("0. Exit");
            Console.WriteLine("Type 'help' for CRON expression examples");
            Console.Write("Select option: ");
        }
        
        static void PrintHelp()
        {
            Console.WriteLine("\n=== CRON Expression Examples ===");
            Console.WriteLine("* * * * *      - Every minute");
            Console.WriteLine("0 * * * *      - Every hour at minute 0");
            Console.WriteLine("*/5 * * * *    - Every 5 minutes");
            Console.WriteLine("0 9 * * *      - Daily at 9:00 AM");
            Console.WriteLine("0 9 * * 1      - Every Monday at 9:00 AM");
            Console.WriteLine("0 9 1 * *      - First day of every month at 9:00 AM");
            Console.WriteLine("0 9 1 1 *      - January 1st at 9:00 AM yearly");
            Console.WriteLine("\nFormat: minute hour day month day-of-week");
            Console.WriteLine("For more info: https://crontab.guru/\n");
        }
        
        static async Task ListEvents()
        {
            if (_calendarService == null) return;
            
            var events = await _calendarService.GetAllEventsAsync();
            
            if (events.Count == 0)
            {
                Console.WriteLine("No events found.");
                return;
            }
            
            Console.WriteLine($"\n=== All Events ({events.Count}) ===");
            for (int i = 0; i < events.Count; i++)
            {
                var e = events[i];
                Console.WriteLine($"{i + 1}. {e.Title} - {_cronService?.GetCronDescription(e.CronExpression)}");
                Console.WriteLine($"   ID: {e.Id}");
                Console.WriteLine($"   Active: {e.IsActive}");
                Console.WriteLine();
            }
        }
        
        static async Task AddEvent()
        {
            if (_calendarService == null || _cronService == null) return;
            
            Console.WriteLine("\n=== Add New Event ===");
            
            Console.Write("Event title: ");
            var title = Console.ReadLine();
            
            Console.Write("Event description: ");
            var description = Console.ReadLine();
            
            Console.Write("CRON expression (e.g., '0 9 * * *' for daily at 9 AM): ");
            var cronExpression = Console.ReadLine();
            
            if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(cronExpression))
            {
                Console.WriteLine("Title and CRON expression are required.");
                return;
            }
            
            if (!_cronService.IsValidCronExpression(cronExpression))
            {
                Console.WriteLine("Invalid CRON expression. Please check the format.");
                return;
            }
            
            try
            {
                var newEvent = await _calendarService.AddEventAsync(title, description ?? "", cronExpression);
                Console.WriteLine($"Event added successfully! ID: {newEvent.Id}");
                _calendarService.PrintEventDetails(newEvent);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error adding event: {ex.Message}");
            }
        }
        
        static async Task RemoveEvent()
        {
            if (_calendarService == null) return;
            
            Console.WriteLine("\n=== Remove Event ===");
            
            var events = await _calendarService.GetAllEventsAsync();
            if (events.Count == 0)
            {
                Console.WriteLine("No events to remove.");
                return;
            }
            
            Console.WriteLine("Available events:");
            for (int i = 0; i < events.Count; i++)
            {
                Console.WriteLine($"{i + 1}. {events[i].Title} (ID: {events[i].Id})");
            }
            
            Console.Write("Enter event number to remove (or 0 to cancel): ");
            if (int.TryParse(Console.ReadLine(), out int choice) && choice > 0 && choice <= events.Count)
            {
                var eventId = events[choice - 1].Id;
                var success = await _calendarService.RemoveEventAsync(eventId);
                if (success)
                {
                    Console.WriteLine("Event removed successfully.");
                }
            }
            else
            {
                Console.WriteLine("Cancelled.");
            }
        }
        
        // Вот сейчас я редактирую здесь! - Добавление метода редактирования события
        static async Task EditEvent()
        {
            if (_calendarService == null || _cronService == null) return;
            
            Console.WriteLine("\n=== Edit Event ===");
            
            var events = await _calendarService.GetAllEventsAsync();
            if (events.Count == 0)
            {
                Console.WriteLine("No events to edit.");
                return;
            }
            
            Console.WriteLine("Available events:");
            for (int i = 0; i < events.Count; i++)
            {
                Console.WriteLine($"{i + 1}. {events[i].Title} (ID: {events[i].Id})");
            }
            
            Console.Write("Enter event number to edit (or 0 to cancel): ");
            if (!int.TryParse(Console.ReadLine(), out int choice) || choice <= 0 || choice > events.Count)
            {
                Console.WriteLine("Cancelled.");
                return;
            }
            
            var selectedEvent = events[choice - 1];
            Console.WriteLine($"\nEditing event: {selectedEvent.Title}");
            Console.WriteLine("Leave field empty to keep current value.");
            
            Console.Write($"New title [{selectedEvent.Title}]: ");
            var newTitle = Console.ReadLine();
            
            Console.Write($"New description [{selectedEvent.Description}]: ");
            var newDescription = Console.ReadLine();
            
            Console.Write($"New CRON expression [{selectedEvent.CronExpression}]: ");
            var newCronExpression = Console.ReadLine();
            
            Console.Write($"Active status (true/false) [{selectedEvent.IsActive}]: ");
            var activeInput = Console.ReadLine();
            bool? newIsActive = null;
            if (!string.IsNullOrWhiteSpace(activeInput) && bool.TryParse(activeInput, out bool activeValue))
            {
                newIsActive = activeValue;
            }
            
            // Use current values if input is empty
            var finalTitle = string.IsNullOrWhiteSpace(newTitle) ? selectedEvent.Title : newTitle;
            var finalDescription = string.IsNullOrWhiteSpace(newDescription) ? selectedEvent.Description : newDescription;
            var finalCronExpression = string.IsNullOrWhiteSpace(newCronExpression) ? selectedEvent.CronExpression : newCronExpression;
            
            var success = await _calendarService.UpdateEventAsync(
                selectedEvent.Id,
                finalTitle != selectedEvent.Title ? finalTitle : null,
                finalDescription != selectedEvent.Description ? finalDescription : null,
                finalCronExpression != selectedEvent.CronExpression ? finalCronExpression : null,
                newIsActive
            );
            
            if (success)
            {
                Console.WriteLine("Event updated successfully!");
            }
            else
            {
                Console.WriteLine("Failed to update event.");
            }
        }
        
        static async Task ViewUpcomingEvents()
        {
            if (_calendarService == null || _cronService == null) return;
            
            Console.WriteLine("\n=== Upcoming Events (next 5) ===");
            
            var events = await _calendarService.GetUpcomingEventsAsync(5);
            
            if (events.Count == 0)
            {
                Console.WriteLine("No upcoming events found.");
                return;
            }
            
            for (int i = 0; i < events.Count; i++)
            {
                var e = events[i];
                var nextOccurrence = _cronService.GetNextOccurrence(e.CronExpression, DateTime.UtcNow);
                Console.WriteLine($"{i + 1}. {e.Title}");
                Console.WriteLine($"   Next: {(nextOccurrence.HasValue ? nextOccurrence.Value.ToString("yyyy-MM-dd HH:mm:ss") : "None")}");
                Console.WriteLine($"   CRON: {e.CronExpression}");
                Console.WriteLine();
            }
        }
        
        static void TestCronExpression()
        {
            if (_cronService == null) return;
            
            Console.WriteLine("\n=== Test CRON Expression ===");
            Console.Write("Enter CRON expression: ");
            var cronExpression = Console.ReadLine();
            
            if (string.IsNullOrWhiteSpace(cronExpression))
            {
                Console.WriteLine("No expression entered.");
                return;
            }
            
            if (!_cronService.IsValidCronExpression(cronExpression))
            {
                Console.WriteLine("Invalid CRON expression.");
                return;
            }
            
            Console.WriteLine("Valid CRON expression!");
            Console.WriteLine($"Description: {_cronService.GetCronDescription(cronExpression)}");
            
            var now = DateTime.UtcNow;
            Console.WriteLine($"\nNext 5 occurrences from now ({now:yyyy-MM-dd HH:mm:ss}):");
            
            var occurrences = _cronService.GetNextOccurrences(cronExpression, now, 5);
            if (occurrences.Count == 0)
            {
                Console.WriteLine("No occurrences found.");
            }
            else
            {
                foreach (var occurrence in occurrences)
                {
                    Console.WriteLine($"  {occurrence:yyyy-MM-dd HH:mm:ss}");
                }
            }
        }
        
        static async Task AddSampleEvents()
        {
            if (_calendarService == null) return;
            
            Console.WriteLine("\nAdding sample events...");
            
            try
            {
                // Daily at 9 AM
                await _calendarService.AddEventAsync(
                    "Morning Standup", 
                    "Daily team meeting", 
                    "0 9 * * *");
                
                // Every 5 minutes (for testing)
                await _calendarService.AddEventAsync(
                    "Test Notification", 
                    "Test event that triggers every 5 minutes", 
                    "*/5 * * * *");
                
                // Every Monday at 10 AM
                await _calendarService.AddEventAsync(
                    "Weekly Planning", 
                    "Weekly planning meeting", 
                    "0 10 * * 1");
                
                // First day of month at 8 AM
                await _calendarService.AddEventAsync(
                    "Monthly Report", 
                    "Generate monthly report", 
                    "0 8 1 * *");
                
                Console.WriteLine("Sample events added successfully!");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error adding sample events: {ex.Message}");
            }
        }
        
        static async Task AddSampleEventsIfNeeded()
        {
            if (_calendarService == null) return;
            
            var events = await _calendarService.GetAllEventsAsync();
            if (events.Count == 0)
            {
                Console.WriteLine("No events found. Adding sample events...\n");
                await AddSampleEvents();
            }
        }
        
        // Вот сейчас я редактирую здесь! - Обработчик уведомлений о событиях
        private static void OnEventTriggered(object? sender, CalendarApp.Models.CalendarEvent e)
        {
            // После уведомления выводим меню заново
            Console.WriteLine(); // Пустая строка для отделения
            PrintMenu();
        }
        
        static void Exit()
        {
            Console.WriteLine("\nStopping calendar service...");
            _calendarService?.StopChecking();
            _running = false;
            Console.WriteLine("Goodbye!");
            Thread.Sleep(1000);
        }
    }
}
