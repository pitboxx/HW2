# Skill: Unified Validation and Exception Handling

## Описание
Навык обеспечивает единый подход к проверкам и выдаче исключений при нехватке или неверных входных данных в методах.

## Цель
Стандартизировать подход к валидации входных данных и обработке исключений для:
1. Предсказуемого поведения приложения
2. Упрощения отладки и логирования
3. Улучшения пользовательского опыта
4. Снижения количества скрытых ошибок

## Анализ текущих практик в CalendarApp

На основе анализа существующего кода определены следующие паттерны:

### 1. **Валидация входных параметров**
- **Проверка на null**: Не всегда выполняется явно
- **Проверка строк**: Проверка на пустоту или null
- **Валидация бизнес-правил**: Выполняется в специализированных сервисах (CronService)
- **Возврат значений**: Использование nullable типов для обозначения ошибок

### 2. **Обработка исключений**
- **Try-catch блоки**: Используются для обработки внешних ошибок (файлы, парсинг)
- **Возврат по умолчанию**: При ошибках возвращаются пустые коллекции или null
- **Логирование**: Console.WriteLine для ошибок
- **Проброс исключений**: Исключения пробрасываются выше только для критических ошибок

### 3. **Возврат ошибок**
- **Nullable типы**: DateTime?, List<T>? для обозначения optional результатов
- **Пустые коллекции**: Возврат new List<T>() вместо null
- **Boolean результаты**: true/false для успеха/ошибки

## Принципы единой валидации

### 1. **Защитное программирование**
- Все публичные методы должны проверять свои входные параметры
- Приватные методы могут предполагать, что входные данные уже проверены
- Проверки должны выполняться как можно раньше (fail fast)

### 2. **Ясность и предсказуемость**
- Поведение при невалидных данных должно быть документировано
- Пользователи API должны понимать, какие исключения могут быть выброшены
- Сообщения об ошибках должны быть информативными

### 3. **Соответствие контракту**
- Методы должны явно документировать свои пред- и постусловия
- Исключения должны соответствовать нарушенным условиям
- Не должно быть скрытых состояний ошибок

## Правила валидации

### Общие правила для всех методов

#### 1. **Проверка параметров на null**
```csharp
public void Method(string parameter)
{
    if (parameter == null)
    {
        throw new ArgumentNullException(nameof(parameter));
    }
    
    // Остальная реализация
}
```

#### 2. **Проверка строк на пустоту**
```csharp
public void Method(string parameter)
{
    if (string.IsNullOrWhiteSpace(parameter))
    {
        throw new ArgumentException("Parameter cannot be empty or whitespace", nameof(parameter));
    }
    
    // Остальная реализация
}
```

#### 3. **Проверка диапазонов**
```csharp
public void Method(int parameter)
{
    if (parameter <= 0)
    {
        throw new ArgumentOutOfRangeException(nameof(parameter), "Parameter must be positive");
    }
    
    // Остальная реализация
}
```

### Специфичные правила для CalendarApp

#### 1. **Валидация событий календаря**
```csharp
public void ValidateCalendarEvent(CalendarEvent event)
{
    if (event == null)
        throw new ArgumentNullException(nameof(event));
    
    if (string.IsNullOrWhiteSpace(event.Title))
        throw new ArgumentException("Event title cannot be empty", nameof(event.Title));
    
    if (string.IsNullOrWhiteSpace(event.CronExpression))
        throw new ArgumentException("CRON expression cannot be empty", nameof(event.CronExpression));
    
    if (!_cronService.IsValidCronExpression(event.CronExpression))
        throw new ArgumentException("Invalid CRON expression", nameof(event.CronExpression));
}
```

#### 2. **Валидация CRON выражений**
```csharp
public void ValidateCronExpression(string cronExpression)
{
    if (string.IsNullOrWhiteSpace(cronExpression))
        throw new ArgumentException("CRON expression cannot be empty", nameof(cronExpression));
    
    if (!_cronService.IsValidCronExpression(cronExpression))
        throw new ArgumentException($"Invalid CRON expression: {cronExpression}", nameof(cronExpression));
}
```

## Правила обработки исключений

### 1. **Когда бросать исключения**
- **ArgumentNullException**: Когда параметр null, а не должен быть
- **ArgumentException**: Когда параметр невалиден (пустая строка, неверный формат)
- **ArgumentOutOfRangeException**: Когда значение вне допустимого диапазона
- **InvalidOperationException**: Когда операция не может быть выполнена в текущем состоянии объекта
- **Custom exceptions**: Для доменно-специфичных ошибок

### 2. **Когда ловить исключения**
- **На границах модулей**: При взаимодействии с внешними системами (файлы, БД, API)
- **Для graceful degradation**: Когда можно продолжить работу с degraded functionality
- **Для логирования**: Когда нужно залогировать ошибку перед пробросом

### 3. **Когда возвращать значения ошибок**
- **Для ожидаемых ошибок**: Когда ошибка является частью нормального flow
- **Для optional результатов**: Когда отсутствие результата - валидное состояние
- **Для performance**: Когда исключения были бы слишком дорогими

## Шаблоны обработки

### Шаблон 1: Валидация с исключениями (публичные методы)
```csharp
public ResultType PublicMethod(InputType input)
{
    // Валидация входных параметров
    if (input == null)
        throw new ArgumentNullException(nameof(input));
    
    if (!IsValid(input))
        throw new ArgumentException("Input is not valid", nameof(input));
    
    try
    {
        // Основная логика
        return PerformOperation(input);
    }
    catch (ExternalDependencyException ex)
    {
        // Логирование и проброс или преобразование
        Console.WriteLine($"External dependency error: {ex.Message}");
        throw new ServiceUnavailableException("Service temporarily unavailable", ex);
    }
}
```

### Шаблон 2: Валидация с возвратом ошибок (внутренние методы)
```csharp
private ValidationResult InternalMethod(InputType input)
{
    // Быстрая проверка
    if (input == null || !IsValid(input))
        return ValidationResult.Invalid("Invalid input");
    
    // Основная логика
    var result = PerformOperation(input);
    
    if (result == null)
        return ValidationResult.NotFound("Result not found");
    
    return ValidationResult.Success(result);
}
```

### Шаблон 3: Обработка внешних ошибок
```csharp
public async Task<List<CalendarEvent>> LoadEventsAsync(string filePath)
{
    if (string.IsNullOrWhiteSpace(filePath))
        throw new ArgumentException("File path cannot be empty", nameof(filePath));
    
    try
    {
        if (!File.Exists(filePath))
            return new List<CalendarEvent>(); // Возврат пустой коллекции вместо исключения
        
        var json = await File.ReadAllTextAsync(filePath);
        var events = JsonSerializer.Deserialize<List<CalendarEvent>>(json, _jsonOptions);
        return events ?? new List<CalendarEvent>();
    }
    catch (JsonException ex)
    {
        // Логирование и возврат пустой коллекции
        Console.WriteLine($"JSON parsing error: {ex.Message}");
        return new List<CalendarEvent>();
    }
    catch (IOException ex)
    {
        // Логирование и проброс
        Console.WriteLine($"IO error: {ex.Message}");
        throw new StorageException("Failed to read events file", ex);
    }
}
```

## Единые классы исключений для CalendarApp

### 1. **StorageException** - для ошибок хранилища
```csharp
public class StorageException : Exception
{
    public StorageException(string message) : base(message) { }
    public StorageException(string message, Exception innerException) : base(message, innerException) { }
}
```

### 2. **CronValidationException** - для ошибок валидации CRON
```csharp
public class CronValidationException : ArgumentException
{
    public CronValidationException(string message, string paramName) : base(message, paramName) { }
}
```

### 3. **CalendarServiceException** - для ошибок сервиса календаря
```csharp
public class CalendarServiceException : InvalidOperationException
{
    public CalendarServiceException(string message) : base(message) { }
    public CalendarServiceException(string message, Exception innerException) : base(message, innerException) { }
}
```

## Процесс валидации

### Шаг 1: Определение требований к валидации
1. Определить обязательные параметры
2. Определить допустимые диапазоны значений
3. Определить бизнес-правила валидации
4. Определить ожидаемое поведение при ошибках

### Шаг 2: Реализация валидации
1. Проверка на null для reference types
2. Проверка строк на пустоту
3. Проверка числовых диапазонов
4. Проверка бизнес-правил
5. Проверка состояний объектов

### Шаг 3: Обработка результатов валидации
1. Бросать исключения для невосстановимых ошибок
2. Возвращать ошибки для ожидаемых проблем
3. Логировать ошибки для отладки
4. Предоставлять информативные сообщения

### Шаг 4: Тестирование валидации
1. Тестирование с валидными данными
2. Тестирование с невалидными данными
3. Тестирование граничных случаев
4. Тестирование исключительных ситуаций

## Интеграция с существующим кодом

### Адаптация текущих методов
Для существующих методов без валидации:
1. Добавить проверки параметров
2. Сохранить обратную совместимость где возможно
3. Документировать изменения в поведении
4. Обновить тесты

### Миграция к единому подходу
1. Начинать с публичных API методов
2. Постепенно обновлять внутренние методы
3. Использовать анализаторы кода для поиска проблем
4. Проводить ревью валидации

## Чеклист валидации

### Для каждого нового метода
- [ ] Проверка параметров на null (reference types)
- [ ] Проверка строк на пустоту (где требуется)
- [ ] Проверка числовых диапазонов
- [ ] Проверка бизнес-правил
- [ ] Информативные сообщения об ошибках
- [ ] Соответствующий тип исключения
- [ ] Документация исключений в XML комментариях

### Для каждого существующего метода при изменении
- [ ] Проверить наличие валидации
- [ ] Добавить недостающие проверки
- [ ] Обновить документацию
- [ ] Обновить тесты

## Примеры применения

### Пример 1: Добавление события
```csharp
public void AddEvent(CalendarEvent newEvent)
{
    // Валидация параметра
    if (newEvent == null)
        throw new ArgumentNullException(nameof(newEvent));
    
    // Валидация содержимого события
    if (string.IsNullOrWhiteSpace(newEvent.Title))
        throw new ArgumentException("Event title cannot be empty", nameof(newEvent));
    
    if (string.IsNullOrWhiteSpace(newEvent.CronExpression))
        throw new ArgumentException("CRON expression cannot be empty", nameof(newEvent));
    
    // Валидация бизнес-правил
    if (!_cronService.IsValidCronExpression(newEvent.CronExpression))
        throw new CronValidationException("Invalid CRON expression", nameof(newEvent.CronExpression));
    
    // Основная логика
    _events.Add(newEvent);
    SaveEvents();
}
```

### Пример 2: Получение событий по диапазону дат
```csharp
public List<CalendarEvent> GetEventsInRange(DateTime start, DateTime end, int maxResults)
{
    // Валидация параметров
    if (start > end)
        throw new ArgumentException("Start date must be before end date", nameof(start));
    
    if (maxResults <= 0)
        throw new ArgumentOutOfRangeException(nameof(maxResults), "Max results must be positive");
    
    if (maxResults > 1000)
        throw new ArgumentOutOfRangeException(nameof(maxResults), "Max results cannot exceed 1000");
    
    try
    {
        // Основная логика
        return _events
            .Where(e => IsEventInRange(e, start, end))
            .Take(maxResults)
            .ToList();
    }
    catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException)
    {
        // Логирование и проброс
        Console.WriteLine($"Error filtering events: {ex.Message}");
        throw;
    }
}
```

## Документирование валидации

### XML комментарии для методов
```csharp
/// <summary>
/// Adds a new calendar event.
/// </summary>
/// <param name="newEvent">The event to add. Must not be null.</param>
/// <exception cref="ArgumentNullException">Thrown when <paramref name="newEvent"/> is null.</exception>
/// <exception cref="ArgumentException">Thrown when event title or CRON expression is empty.</exception>
/// <exception cref="CronValidationException">Thrown when CRON expression is invalid.</exception>
public void AddEvent(CalendarEvent newEvent)
{
    // Реализация
}
```

### Документация поведения при ошибках
```markdown
## Поведение при ошибках

### Метод AddEvent
- **Null event**: ArgumentNullException
- **Empty title**: ArgumentException с сообщением "Event title cannot be empty"
- **Invalid CRON**: CronValidationException с деталями ошибки

### Метод GetEventsInRange
- **Invalid date range**: ArgumentException с сообщением "Start date must be before end date"
- **Invalid maxResults**: ArgumentOutOfRangeException с допустимым диапазоном
```

## Интеграция с другими навыками

### Связь с навыком "Уточняющие вопросы"
При неясных требованиях к валидации:
1. Задать вопросы о допустимых значениях
2. Уточнить поведение при ошибках
3. Предложить варианты обработки исключений

### Связь с навыком "Единый стиль кода"
Единый стиль для:
1. Форматирования проверок
2. Именования исключений
3. Структуры try-catch блоков
4. Документирования исключений