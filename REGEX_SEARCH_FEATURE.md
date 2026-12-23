# Regular Expression Search Feature

## Overview
The Search feature now supports **regular expression (regex) patterns** for advanced speaker searches. This allows users to perform powerful pattern-based searches beyond simple text matching.

## How to Use

### Enabling Regex Mode
1. Go to the **Search** tab
2. In the left panel, find the **"Filter Options"** section
3. Check the **"Use Regular Expressions"** checkbox
4. Enter your regex pattern in the search box
5. Click **Search** or enable a filter (Program/Year)

### Common Regex Patterns

#### Match All Speakers (with Program/Year filter)
- Pattern: `.*`
- Example: Search `.*` with "Filter by Program" enabled and select "CBE Annual Meeting"
- Result: Shows all speakers who appeared at the CBE Annual Meeting

#### Match Names Starting With a Letter
- Pattern: `^D.*`
- Result: Matches all speakers whose names start with "D" (Dick, David, Donna, etc.)

#### Match Names Ending With a Letter
- Pattern: `.*son$`
- Result: Matches names ending in "son" (Johnson, Wilson, Jackson, etc.)

#### Match Specific Words
- Pattern: `.*Energy.*`
- Result: Matches speakers whose name OR affiliation contains "Energy"

#### Match Multiple Patterns (OR logic)
- Pattern: `(Dick|David)`
- Result: Matches speakers named either "Dick" OR "David"

#### Match Exact Phrase
- Pattern: `^Dick Moore$`
- Result: Matches only "Dick Moore" exactly

## How It Works

### Normal Search (Regex Disabled)
- Performs case-insensitive **contains** matching
- Searches: Speaker Name, Aliases, and Affiliation
- Example: "Energy" matches "Dick Moore - Energy Solutions"

### Regex Search (Regex Enabled)
- Compiles the search text as a regular expression
- Uses `Regex.IsMatch()` with `RegexOptions.IgnoreCase`
- Searches: Speaker Name, Aliases, and Affiliation
- Example: `.*Energy.*` matches any speaker with "Energy" anywhere in name or affiliation

### Error Handling
- Invalid regex patterns show: **"Invalid regular expression pattern"**
- Search is cancelled if the pattern is malformed
- Common errors: Unmatched parentheses, invalid escape sequences

## Implementation Details

### Files Modified
1. **ViewModels/SearchViewModel.cs**
   - Added `UseRegex` property (line 34)
   - Added regex compilation logic in `SearchAsync()` (lines 92-109)
   - Added try-catch for invalid patterns
   - Uses `RegexOptions.IgnoreCase | RegexOptions.Compiled`
   - Conditional matching based on regex mode (lines 125-141)

2. **Views/SearchView.axaml**
   - Added checkbox: "Use Regular Expressions" (line 71)
   - Added example text block with common patterns (line 72)

### Code Flow
```csharp
// In SearchAsync()
var useRegex = UseRegex;

// Compile regex if enabled
Regex? compiledRegex = null;
if (useRegex && !string.IsNullOrWhiteSpace(SearchText))
{
    try
    {
        compiledRegex = new Regex(searchText, RegexOptions.IgnoreCase | RegexOptions.Compiled);
    }
    catch (ArgumentException)
    {
        StatusMessage = "Invalid regular expression pattern";
        IsSearching = false;
        return;
    }
}

// In the filter logic:
if (useRegex && compiledRegex != null)
{
    // Regex mode
    nameMatch = compiledRegex.IsMatch(s.Name) ||
                s.Aliases.Any(a => compiledRegex.IsMatch(a.AliasName));
    affiliationMatch = !string.IsNullOrEmpty(s.Affiliation) && 
                       compiledRegex.IsMatch(s.Affiliation);
}
else
{
    // Normal contains mode
    var searchLower = searchText.ToLower();
    nameMatch = s.Name.ToLower().Contains(searchLower) ||
                s.Aliases.Any(a => a.AliasName.ToLower().Contains(searchLower));
    affiliationMatch = !string.IsNullOrEmpty(s.Affiliation) &&
                s.Affiliation.ToLower().Contains(searchLower);
}
```

## Use Cases

### 1. Find All Speakers from a Program
- **Scenario**: You want to see everyone who spoke at "CBE Annual Meeting"
- **Steps**:
  1. Enable "Use Regular Expressions"
  2. Enter `.*` in search box
  3. Enable "Filter by Program"
  4. Select "CBE Annual Meeting"
  5. Click Search

### 2. Find Speakers with Specific Suffixes
- **Scenario**: Find all speakers with "Jr." or "III" in their name
- **Pattern**: `.*(Jr\.|III)$`

### 3. Find Speakers by First Initial
- **Scenario**: Find all speakers whose first name starts with "S"
- **Pattern**: `^S\s.*`

### 4. Find Speakers with Topics Containing Specific Words
- **Scenario**: Find speakers whose affiliation contains "Energy" or "Power"
- **Pattern**: `.*(Energy|Power).*`

## Testing Checklist
- [x] Build succeeds without errors
- [x] Regex checkbox appears in UI
- [x] Example text displays correctly
- [x] Valid regex patterns work (e.g., `.*`, `^D.*`)
- [x] Invalid regex patterns show error message
- [x] Regex works with Program/Year filters
- [x] Normal search still works when regex is disabled

## Notes
- Regex matching is **case-insensitive** by default
- Regex applies to **Name**, **Aliases**, and **Affiliation** fields
- Empty search with regex enabled + Program filter = All speakers from that program
- The `.*` pattern matches zero or more characters in regex
- Build: `dotnet build` succeeds with no errors
- **PDF Export**: After exporting, the PDF automatically opens in the default PDF viewer
- **Auto-populate**: When regex is enabled and search text is blank, `.*` is automatically inserted

## Example Scenarios

| Goal | Search Text | Enable Regex | Enable Program Filter | Select Program |
|------|-------------|--------------|----------------------|----------------|
| All speakers | (empty) | No | No | - |
| All speakers from CBE Annual Meeting | `.*` | Yes | Yes | CBE Annual Meeting |
| Names starting with "D" | `^D.*` | Yes | No | - |
| Affiliation contains "Energy" | `.*Energy.*` | Yes | No | - |
| Names: Dick OR David | `(Dick\|David)` | Yes | No | - |

