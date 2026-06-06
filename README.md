# Makku.Temporal

Makku.Temporal is a lightweight, high-performance C# library for temporal data, focusing on ISO 8601 durations and intervals. It is designed to be familiar to users of the .NET Base Class Library (BCL).

## Features

### Flexible Parsing
`Duration.TryParse` automatically handles:
- **ISO 8601:** Standard format (e.g., `P1Y2M3D`, `PT1H`).
- **Human-Readable:** Common formats (e.g., `3h15m`, `1d1h20m`).

### Custom Formatting
Supports `ToString` with format strings:
- **Standard:** `"I"` (ISO 8601), `"H"` (Human-readable), `"B"` (Bare).
- **Custom:** Use `DurationFormats` constants or custom strings (e.g., `"h:m:s"`).

### Performance
Designed for allocation-free operations using `ReadOnlySpan<char>` and `ISpanFormattable`, mirroring BCL performance standards.

## Usage

### Parsing
```csharp
if (Duration.TryParse("1d2h30m", null, out var duration))
{
    // ...
}
```

### Formatting
```csharp
var duration = new Duration(0, 0, 0, 0, 3, 15, 0);

// Using standard constant
string iso = duration.ToString(DurationFormats.ISO);

// Using custom format
string custom = duration.ToString(DurationFormats.HoursMinutesSeconds); 
```

## Documentation & Discovery
- Available formats are discoverable via `DurationFormats` constants.
- Rich XML documentation on `ToString` methods provides immediate IDE help.
- External Annotations (`Makku.Temporal.ExternalAnnotations.xml`) provide additional IDE hints without dependencies.
